using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ONE general-purpose component for objects a skill spawns that act on their own after the cast:
/// zones, armor, auras, summons, moving waves and projectiles. No per-skill subclass: the logic lives in the tome.
///
/// - Keyframes on this object's own Animator call <see cref="OnSkillAnimEvent"/> → tome.HandleObjectEvent.
///   Objects without a clip can send themselves an event on a timer with <see cref="Repeat"/>.
/// - Contact: with <see cref="ContactHits"/> on, every target touching the object is reported once to tome.OnObjectHit.
/// - Projectiles (<see cref="MakeProjectile"/>): fly, pierce, bounce, stop at walls, then tome.OnObjectImpact.
/// - An optional lifetime ends in tome.OnObjectExpired (default: Release).
/// - Every frame: tome.UpdateObject (summons that move, auras).
///
/// Spawn it with SkillTomeSO.SpawnObject or Fire. It comes from its tome's pool in PrefabPool, so state is reset on
/// every spawn. Release deactivates it for reuse; it's only destroyed when its tome is unequipped.
/// No collider is needed: contact uses physics overlap queries.
/// </summary>
public class SkillObject : MonoBehaviour
{
    readonly Dictionary<string, object> data = new ();
    readonly HashSet<GameObject> alreadyHit = new ();

    Animator animator;
    ParticleSystem[] particles;
    float expiresAt, distanceTravelled, maxDistance, repeatInterval, nextRepeatAt;
    string repeatEvent;
    int pierceLeft, bouncesLeft;
    bool released, isProjectile;

    /// <summary>The tome that spawned this; it runs all of this object's logic.</summary>
    public SkillTomeSO Tome { get; private set; }
    /// <summary>The caster's SkillManager (and through it the Player).</summary>
    public SkillManager Caster { get; private set; }
    public Player Owner => Caster ? Caster.Player : null;
    public float SpawnTime { get; private set; }
    /// <summary>Seconds since this was spawned.</summary>
    public float Age => Time.time - SpawnTime;
    /// <summary>Units per second along Direction (0 = stays put). Waves, walls and projectiles set this.</summary>
    public float Speed { get; set; }
    public Vector2 Direction { get; set; } = Vector2.right;
    /// <summary>When true, stays on the caster (armor, auras).</summary>
    public bool FollowCaster { get; set; }
    /// <summary>When set, stays on this target (tethers, vines, chains).</summary>
    public Transform Attached { get; set; }
    /// <summary>A target the object works on (Siphon's vines, Shackle's chains, a summon's enemy, a homing target).</summary>
    public Collider2D Target { get; set; }
    /// <summary>Degrees per second it turns toward Target while moving (0 = flies straight).</summary>
    public float Homing { get; set; }
    /// <summary>Size of the area it covers: a circle of this radius, or a box when BoxSize is set.</summary>
    public float Radius { get; set; } = 1;
    /// <summary>Width (across Direction) and depth (along it) of a box area; zero = use Radius.</summary>
    public Vector2 BoxSize { get; set; }
    /// <summary>Report each target touching the object once to tome.OnObjectHit.</summary>
    public bool ContactHits { get; set; }
    public Vector2 Position => transform.position;
    /// <summary>What this object is for its tome ("armor", "zone", "shard"), so a tome can tell its objects apart.</summary>
    public string Kind { get; set; }
    /// <summary>
    /// A summon: something the skill leaves on the field that attacks on its own (Synthesize's spirit, Tesla's coil,
    /// Whirlwind's tornado). Its hits are boosted by the Summon Damage Bonus stat. Set by the tome after spawning.
    /// </summary>
    public bool IsSummon { get; set; }
    /// <summary>A visual only (SkillTomeSO.SpawnVisual): never calls into the tome, just expires.</summary>
    public bool IsVisualOnly { get; set; }

    /// <summary>Raised once when this object is released, before it goes back to the pool.</summary>
    public event Action<SkillObject> Released;

    // Every skill object out in the world, and released ones still fading out their particles.
    static readonly HashSet<SkillObject> live = new (), fading = new ();

    /// <summary>
    /// Room change: returns every skill object left in the room to its pool at once (zones, summons, projectiles,
    /// effects still fading out), firing their Released events as usual. Objects that follow the player
    /// (FollowCaster: buff visuals like Fortify's armor or Reroute's charge) travel with them and are kept.
    /// </summary>
    public static void ReleaseLeftBehind()
    {
        foreach (SkillObject skillObject in new List<SkillObject>(live))
        {
            if (!skillObject) { live.Remove(skillObject); continue; }
            if (skillObject.FollowCaster) continue;
            skillObject.ReleaseNow();
        }
        foreach (SkillObject skillObject in new List<SkillObject>(fading))
        {
            fading.Remove(skillObject);
            if (!skillObject) continue;
            skillObject.StopAllCoroutines();
            PrefabPool.Release(skillObject.gameObject);
        }
    }

    void Awake()
    {
        animator = GetComponent<Animator>();
        particles = GetComponentsInChildren<ParticleSystem>(true);
        SortingLayers.MoveToEffects(gameObject);   // skill visuals draw over enemies and the player
    }

    void OnDestroy()
    {
        live.Remove(this);
        fading.Remove(this);
    }

    /// <summary>Called by SkillTomeSO.SpawnObject right after the pool hands this out.</summary>
    public void Initialize(SkillTomeSO tome, SkillManager caster, float lifetime = 0)
    {
        Tome = tome;
        Caster = caster;
        SpawnTime = Time.time;
        expiresAt = lifetime > 0 ? Time.time + lifetime : float.PositiveInfinity;
        Speed = 0;
        Direction = Vector2.right;
        FollowCaster = false;
        Attached = null;
        Target = null;
        IsSummon = false;
        Homing = 0;
        Radius = 1;
        BoxSize = Vector2.zero;
        ContactHits = false;
        IsVisualOnly = false;
        Kind = null;
        isProjectile = false;
        distanceTravelled = 0;
        maxDistance = 0;
        pierceLeft = 0;
        bouncesLeft = 0;
        repeatEvent = null;
        released = false;
        data.Clear();
        alreadyHit.Clear();
        Released = null;
        live.Add(this);
    }

    /// <summary>Turns this into a projectile (used by SkillTomeSO.Fire). pierce -1 = passes through everything.</summary>
    public void MakeProjectile(Vector2 direction, float speed, float range, int pierce, int bounces, float radius)
    {
        isProjectile = true;
        ContactHits = true;
        Direction = direction.normalized;
        Speed = speed;
        maxDistance = range;
        pierceLeft = pierce;
        bouncesLeft = bounces;
        Radius = radius;
    }

    /// <summary>Sends itself eventName every interval seconds (zones and auras without their own clip).</summary>
    public void Repeat(string eventName, float interval)
    {
        repeatEvent = eventName;
        repeatInterval = Mathf.Max(interval, 0.02f);
        nextRepeatAt = Time.time + repeatInterval;
    }

    public void StopRepeat() => repeatEvent = null;

    void Update()
    {
        if (released || !Tome) return;

        if (IsVisualOnly)
        {
            Move();
            if (Time.time >= expiresAt) Release();
            return;
        }

        Move();
        if (released) return;

        if (ContactHits) CheckContacts();
        if (released) return;

        if (repeatEvent != null && Time.time >= nextRepeatAt)
        {
            nextRepeatAt += repeatInterval;
            Tome.HandleObjectEvent(this, repeatEvent);
            if (released) return;
        }

        Tome.UpdateObject(this);
        if (released) return;

        if (Time.time >= expiresAt)
        {
            expiresAt = float.PositiveInfinity;   // fire once; the tome may play a closing clip before releasing
            Tome.OnObjectExpired(this);
        }
    }

    void Move()
    {
        if (Attached) { transform.position = Attached.position; return; }
        if (FollowCaster && Caster) { transform.position = Caster.transform.position; return; }
        if (Speed == 0) return;

        if (Homing > 0 && Target)
        {
            Vector2 toTarget = (Vector2)Target.transform.position - Position;
            float maxTurn = Homing * Mathf.Deg2Rad * Time.deltaTime;
            Direction = Vector3.RotateTowards(Direction, toTarget.normalized, maxTurn, 0);
        }

        Vector2 step = Direction.normalized * Speed * Time.deltaTime;
        transform.position += (Vector3)step;
        transform.right = Direction;
        distanceTravelled += step.magnitude;

        if (isProjectile && HitWall()) return;
        if (maxDistance > 0 && distanceTravelled >= maxDistance) Impact();
    }

    bool HitWall()
    {
        foreach (Collider2D nearby in Physics2D.OverlapCircleAll(Position, Radius * 0.5f))
        {
            if (!IsWall(nearby)) continue;
            if (bouncesLeft > 0)
            {
                bouncesLeft--;
                Vector2 normal = Position - nearby.ClosestPoint(Position);
                if (normal.sqrMagnitude < 0.0001f) normal = -Direction;
                Direction = Vector2.Reflect(Direction, normal.normalized);
                transform.position += (Vector3)(normal.normalized * 0.1f);
                alreadyHit.Clear();   // a bounce can hit the same enemies again
                Tome.HandleObjectEvent(this, SkillEvents.Bounce);
                return true;
            }
            Impact();
            return true;
        }
        return false;
    }

    bool IsWall(Collider2D nearby)
    {
        if (!nearby || nearby.isTrigger) return false;
        if (Caster && nearby.transform.IsChildOf(Caster.transform)) return false;
        if (nearby.GetComponentInParent<SkillObject>()) return false;
        if (nearby.GetComponentInParent<Being>()) return false;
        return !Targets.IsHittable(nearby);
    }

    void CheckContacts()
    {
        foreach (Collider2D target in TargetsInside())
        {
            if (!FirstHitOn(target)) continue;
            Tome.OnObjectHit(this, target);
            if (released) return;
            if (!isProjectile) continue;
            if (pierceLeft == 0) { Impact(); return; }
            if (pierceLeft > 0) pierceLeft--;
        }
    }

    void Impact()
    {
        if (released) return;
        Tome.OnObjectImpact(this, Position);
        Release();
    }

    /// <summary>Everything hittable inside this object's area right now (not the caster).</summary>
    public List<Collider2D> TargetsInside()
    {
        Transform caster = Caster ? Caster.transform : null;
        if (BoxSize == Vector2.zero) return Targets.Circle(Position, Radius, caster);
        Vector2 back = Position - Direction.normalized * (BoxSize.y / 2f);
        return Targets.Line(back, Direction, BoxSize.y, BoxSize.x, caster);
    }

    /// <summary>Called by every keyframe in this object's own clips.</summary>
    public void OnSkillAnimEvent(string eventName)
    {
        if (released || !Tome || IsVisualOnly) return;
        Tome.HandleObjectEvent(this, eventName);
    }

    /// <summary>Plays a state on this object's own Animator.</summary>
    public void Play(string stateName)
    {
        if (animator) animator.CrossFade(stateName, 0, 0);
    }

    /// <summary>Sets or changes the lifetime from now (Fortify upgrade A extends it). 0 = no limit.</summary>
    public void SetLifetime(float seconds)
    {
        expiresAt = seconds > 0 ? Time.time + seconds : float.PositiveInfinity;
    }

    public void AddLifetime(float seconds)
    {
        if (!float.IsPositiveInfinity(expiresAt)) expiresAt += seconds;
    }

    /// <summary>Seconds left before OnObjectExpired, or infinity.</summary>
    public float TimeLeft => float.IsPositiveInfinity(expiresAt) ? float.PositiveInfinity : Mathf.Max(expiresAt - Time.time, 0);

    /// <summary>
    /// True the first time it's called for this target, false after: for objects that should hit each
    /// enemy once as they pass (Gale, Eruption's wave).
    /// </summary>
    public bool FirstHitOn(Collider2D target) => target && alreadyHit.Add(target.gameObject);

    /// <summary>Forget who was hit, so contact hits can land again (a zone that re-hits every pulse).</summary>
    public void ClearHits() => alreadyHit.Clear();

    public bool IsReleased => released;

    /// <summary>
    /// Removes this object and returns it to the pool. Particle systems stop emitting, and the object goes back
    /// to the pool only once their last particles have died, so effects fade out instead of popping.
    /// </summary>
    public void Release() => Release(false);

    /// <summary>Like Release, but back to the pool this frame, without letting particles fade out.</summary>
    public void ReleaseNow() => Release(true);

    void Release(bool immediate)
    {
        if (released) return;
        released = true;
        live.Remove(this);
        Released?.Invoke(this);
        Released = null;

        if (immediate || particles.Length == 0 || !gameObject.activeInHierarchy)
        {
            PrefabPool.Release(gameObject);
            return;
        }
        foreach (ParticleSystem layer in particles)
            if (layer) layer.Stop(false, ParticleSystemStopBehavior.StopEmitting);
        fading.Add(this);
        StartCoroutine(ReleaseWhenParticlesDie());
    }

    IEnumerator ReleaseWhenParticlesDie()
    {
        while (AnyParticlesAlive()) yield return null;
        fading.Remove(this);
        PrefabPool.Release(gameObject);
    }

    bool AnyParticlesAlive()
    {
        foreach (ParticleSystem layer in particles)
            if (layer && layer.IsAlive(false)) return true;
        return false;
    }

    // ---- Per-object data (written <object>.<name> in the specs) ----

    public void Set(string key, object value) => data[key] = value;
    public bool Has(string key) => data.ContainsKey(key);
    public T Get<T>(string key, T fallback = default)
    {
        return data.TryGetValue(key, out object value) && value is T typed ? typed : fallback;
    }

    public bool Flag(string key) => Get(key, false);
}
