using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Owns the cast of every event-driven skill. Lives on the player, next to its Animator,
/// so skill clips on the player's Animator call <see cref="OnSkillAnimEvent"/> directly.
///
/// Lifecycle: HotbarManager → <see cref="StartSkill"/> → keyframes → <see cref="OnSkillAnimEvent"/>
/// → tome.HandleEvent → ... → the skill's Recovery case calls <see cref="EndSkill"/>.
///
/// Player adds this component at runtime if the prefab doesn't have it yet.
/// </summary>
public class SkillManager : MonoBehaviour, IHitModifier
{
    /// <summary>A rule that changes or cancels a hit the player takes. Return false to ignore the hit.</summary>
    public delegate bool IncomingHitRule(ref AttackData data);

    Player player;
    Animator animator;
    Movement movement;
    Health health;
    HotbarManager hotbarManager;
    Rigidbody2D body;
    Coroutine dashRoutine;

    readonly Dictionary<string, object> data = new ();
    readonly List<IncomingHitRule> incomingHitRules = new ();
    readonly List<SkillObject> liveObjects = new ();
    SkillObject castFx;
    bool windingUp;
    readonly Dictionary<string, float> firstEventTimes = new ();

    // The charge-up runs over the first clip's wind-up (up to its first event), if it's long enough to read.
    const float MinWindup = 0.1f, MaxWindup = 0.6f;
    float timedInvincibleUntil;
    bool timedInvincible;
    bool invincibleBySkill;

    /// <summary>The skill being cast, or null.</summary>
    public SkillTomeSO ActiveSkill { get; private set; }
    /// <summary>Hotbar slot of the skill being cast, or -1.</summary>
    public int ActiveSlot { get; private set; } = -1;
    public bool IsCasting => ActiveSkill != null;
    /// <summary>While true, Player ignores its own move input (dashes, roots, recoil).</summary>
    public bool MovementOverridden { get; private set; }
    public float CastStartTime { get; private set; }

    /// <summary>Mouse position in the world when the cast started.</summary>
    public Vector2 AimPoint { get; private set; }
    /// <summary>Unit direction from the player to <see cref="AimPoint"/>.</summary>
    public Vector2 AimDirection { get; private set; }

    public Player Player => player;
    public Vector2 Position => transform.position;

    /// <summary>Raised when a cast starts and when it ends (with the tome).</summary>
    public event Action<SkillTomeSO> SkillStarted, SkillEnded;

    void Awake()
    {
        player = GetComponent<Player>();
        animator = GetComponent<Animator>();
        movement = GetComponent<Movement>();
        health = GetComponent<Health>();
        hotbarManager = GetComponent<HotbarManager>();
        body = GetComponent<Rigidbody2D>();
    }

    void Update()
    {
        if (timedInvincible && Time.time >= timedInvincibleUntil)
        {
            timedInvincible = false;
            if (!invincibleBySkill && health) health.SetInvincibility(false);
        }

        if (!IsCasting) return;
        ActiveSkill.UpdateCast(this);
        if (!IsCasting) return;
        float limit = ActiveSkill.MaxCastTime;
        if (limit <= 0 || Time.time - CastStartTime < limit) return;

        Debug.LogWarning($"{ActiveSkill.name}: no Recovery event after {limit}s, ending the cast. " +
            $"Check that its clips call OnSkillAnimEvent(\"{SkillEvents.Recovery}\").", ActiveSkill);
        EndSkill();
    }

    void OnDisable()
    {
        // Death, scene change: never leave the player rooted or invincible.
        if (IsCasting) EndSkill();
    }

    /// <summary>Captures the mouse aim for this cast (before CanStart, so it can check the aimed target).</summary>
    void CaptureAim()
    {
        AimPoint = MainCamera.MouseWorldPosition();
        Vector2 toAim = AimPoint - Position;
        AimDirection = toAim.sqrMagnitude > 0.0001f ? toAim.normalized : Vector2.right;
    }

    /// <summary>
    /// Starts a cast: checks CanStart, spends the cost, locks other skills and attacks (and movement, unless
    /// tome.AllowsMovement), plays the first clip.
    /// </summary>
    public bool StartSkill(SkillTomeSO tome, int slot)
    {
        if (!tome || IsCasting) return false;
        if (player.IsDashing) return false;       // the skill clip would cut the dash animation before it turns the dash off
        if (!player.CanUseSkills && !tome.UsableWhileStunned) return false;
        CaptureAim();
        if (!tome.CanStart(this)) return false;
        if (!player.ConsumeResource(tome.CombatResource, tome.ResourceCost)) return false;

        ActiveSkill = tome;
        ActiveSlot = slot;
        data.Clear();
        CastStartTime = Time.time;

        SkillStarted?.Invoke(tome);
        if (!tome.AllowsMovement) OverrideMovement(true);   // restored by EndSkill
        castFx = tome.SpawnCastEffect(this, false);

        if (string.IsNullOrEmpty(tome.FirstClip))
        {
            Debug.LogWarning($"{tome.name} has no First Clip set, so the cast can't play.", tome);
            EndSkill();
            return true;
        }

        Play(tome.FirstClip);
        float windup = FirstEventTime(tome.FirstClip);
        windingUp = windup >= MinWindup && tome.StartCharge(this, Mathf.Min(windup, MaxWindup));
        return true;
    }

    /// <summary>
    /// Runs an instant skill (no clip, no casting state): checks and pays like StartSkill, runs tome.CastInstant,
    /// then sets the cooldown. Works while dashing (Vanish triggers on the dash itself).
    /// </summary>
    public bool CastInstant(SkillTomeSO tome, int slot)
    {
        if (!tome || IsCasting) return false;
        if (!player.CanUseSkills && !tome.UsableWhileStunned) return false;
        CaptureAim();
        if (!tome.CanStart(this)) return false;
        if (!player.ConsumeResource(tome.CombatResource, tome.ResourceCost)) return false;

        // A one-frame cast, so tome.SetCooldown and per-cast data work the same as for clip skills.
        ActiveSkill = tome;
        ActiveSlot = slot;
        data.Clear();
        CastStartTime = Time.time;
        SkillStarted?.Invoke(tome);
        tome.SpawnCastEffect(this, true);
        tome.CastInstant(this);
        EndSkill();
        tome.AfterInstantCast(this);
        return true;
    }

    /// <summary>
    /// Moves the player to a point over a duration, ignoring walls' push-back only as much as physics allows.
    /// onPass is called once for every hittable target touched on the way (Rush); onArrive when it ends (Comet).
    /// </summary>
    public void DashTo(Vector2 destination, float duration, float passRadius = 0.6f, Action<Collider2D> onPass = null, Action onArrive = null)
    {
        if (dashRoutine != null) StopCoroutine(dashRoutine);
        dashRoutine = StartCoroutine(DashRoutine(destination, Mathf.Max(duration, 0.01f), passRadius, onPass, onArrive));
    }

    public bool IsSkillDashing => dashRoutine != null;

    IEnumerator DashRoutine(Vector2 destination, float duration, float passRadius, Action<Collider2D> onPass, Action onArrive)
    {
        if (movement) movement.AddLock();   // stops Movement from overwriting the position each physics step
        Vector2 start = Position;
        HashSet<GameObject> passed = new ();
        float elapsed = 0;

        while (elapsed < 1)
        {
            elapsed = Mathf.Min(elapsed + Time.fixedDeltaTime / duration, 1);
            Vector2 next = Vector2.Lerp(start, destination, elapsed);
            if (body) body.MovePosition(next);
            else transform.position = next;

            if (onPass != null)
                foreach (Collider2D passedTarget in Targets.Circle(next, passRadius, transform))
                    if (passed.Add(passedTarget.gameObject)) onPass(passedTarget);

            yield return new WaitForFixedUpdate();
        }

        if (movement) movement.RemoveLock();
        dashRoutine = null;
        onArrive?.Invoke();
    }

    /// <summary>Called by every keyframe of every skill clip on the player's Animator.</summary>
    public void OnSkillAnimEvent(string eventName)
    {
        if (!IsCasting) return;   // a clip still fading out after the cast ended
        if (windingUp)
        {
            // The wind-up is over: the charge bursts as the skill acts (it just fades if the cast is cancelled).
            windingUp = false;
            ActiveSkill.EndCharge(this, eventName != SkillEvents.Recovery);
        }
        ActiveSkill.HandleEvent(this, eventName);
    }

    /// <summary>Seconds from the start of a clip to its first skill event, or 0 if there's none (cached per clip).</summary>
    float FirstEventTime(string clipName)
    {
        if (string.IsNullOrEmpty(clipName) || !animator || !animator.runtimeAnimatorController) return 0;
        if (firstEventTimes.TryGetValue(clipName, out float cached)) return cached;
        float first = 0;
        foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips)
        {
            if (!clip || clip.name != clipName) continue;
            float earliest = float.MaxValue;
            foreach (AnimationEvent animationEvent in clip.events)
                if (animationEvent.functionName == nameof(OnSkillAnimEvent)) earliest = Mathf.Min(earliest, animationEvent.time);
            if (earliest < float.MaxValue) first = earliest;
            break;
        }
        firstEventTimes[clipName] = first;
        return first;
    }

    /// <summary>
    /// Plays an Animator state on the player's base layer, from its start. Playing the state that's already
    /// playing restarts it (CrossFade alone ignores that, so a clip replayed per target never sent its events again).
    /// </summary>
    public void Play(string stateName)
    {
        if (!animator) return;
        int hash = Animator.StringToHash(stateName);
        if (animator.GetCurrentAnimatorStateInfo(0).shortNameHash == hash) animator.Play(hash, 0, 0f);
        else animator.CrossFade(hash, 0, 0);
    }

    /// <summary>Stop (true) or restore (false) the player's own move input.</summary>
    public void OverrideMovement(bool on)
    {
        MovementOverridden = on;
        if (on && movement) movement.SetMovement(Vector2.zero);
    }

    /// <summary>Skill i-frames. Kept apart from the dash's own invincibility, and always cleared when the cast ends.</summary>
    public void SetInvincible(bool on)
    {
        invincibleBySkill = on;
        if (health) health.SetInvincibility(on || timedInvincible);
    }

    /// <summary>Writes the cooldown of the tome's hotbar slot.</summary>
    public void SetCooldown(SkillTomeSO tome, float seconds)
    {
        int slot = tome == ActiveSkill ? ActiveSlot : -1;
        if (hotbarManager) hotbarManager.SetSkillCooldown(slot >= 0 ? slot : hotbarManager.GetSkillSlot(tome), seconds);
    }

    /// <summary>Ends the cast: sets the cooldown, restores movement, clears skill i-frames, unlocks.</summary>
    public void EndSkill()
    {
        if (!IsCasting) return;
        SkillTomeSO tome = ActiveSkill;

        tome.SetCooldown(this);
        tome.OnCastEnded(this);
        OverrideMovement(false);
        if (dashRoutine != null)
        {
            StopCoroutine(dashRoutine);
            dashRoutine = null;
            if (movement) movement.RemoveLock();
        }
        if (invincibleBySkill) SetInvincible(false);
        windingUp = false;
        tome.EndCharge(this, false);   // a charge cut short (stun, cast limit) just fades
        if (castFx)
        {
            castFx.Release();
            castFx = null;
        }

        ActiveSkill = null;
        ActiveSlot = -1;
        data.Clear();
        SkillEnded?.Invoke(tome);
    }

    /// <summary>
    /// Incoming hits on the player: the casting skill gets a say first (Parry negates a melee hit),
    /// then every rule added by effects that outlive the cast (Refract armor).
    /// </summary>
    public bool ModifyIncoming(ref AttackData hit)
    {
        if (IsCasting && !ActiveSkill.ModifyIncoming(this, ref hit)) return false;
        for (int i = incomingHitRules.Count - 1; i >= 0; i--)
            if (!incomingHitRules[i](ref hit)) return false;
        return true;
    }

    /// <summary>Adds a rule for hits the player takes, until RemoveIncomingHitRule (armor, auras).</summary>
    public void AddIncomingHitRule(IncomingHitRule rule)
    {
        if (rule != null) incomingHitRules.Add(rule);
    }

    public void RemoveIncomingHitRule(IncomingHitRule rule) => incomingHitRules.Remove(rule);

    public HotbarManager Hotbar => hotbarManager;
    public Movement Movement => movement;

    /// <summary>I-frames for a set time, outside of any cast (Vanish).</summary>
    public void GrantInvincibility(float seconds)
    {
        timedInvincible = true;
        timedInvincibleUntil = Mathf.Max(timedInvincibleUntil, Time.time + seconds);
        if (health) health.SetInvincibility(true);
    }

    /// <summary>Tracks a spawned object until it's released (SkillTomeSO.SpawnObject does this).</summary>
    public void Register(SkillObject skillObject)
    {
        if (!skillObject || liveObjects.Contains(skillObject)) return;
        liveObjects.Add(skillObject);
        skillObject.Released += released => liveObjects.Remove(released);
    }

    /// <summary>
    /// A tome left the hotbar: ends its cast if it's casting, releases its live objects (so their cleanup runs:
    /// armor rules removed, etc.), then destroys every instance of its effects, active or pooled.
    /// </summary>
    public void DestroyEffects(SkillTomeSO tome)
    {
        if (tome is null) throw new ArgumentNullException(nameof(tome));
        if (IsCasting && ActiveSkill == tome) EndSkill();
        foreach (SkillObject skillObject in new List<SkillObject>(liveObjects))
            if (skillObject && skillObject.Tome == tome && !skillObject.IsReleased) skillObject.Release();
        liveObjects.RemoveAll(released => !released || released.Tome == tome);
        PrefabPool.DestroyOwned(tome);
    }

    /// <summary>A live spawned object of a tome with this kind, or null.</summary>
    public SkillObject FindObject(SkillTomeSO tome, string kind)
    {
        foreach (SkillObject skillObject in liveObjects)
            if (skillObject && !skillObject.IsReleased && skillObject.Tome == tome && skillObject.Kind == kind) return skillObject;
        return null;
    }

    // ---- Per-cast data (written skillManager.<name> in the specs), cleared when the next cast starts ----

    public void Set(string key, object value) => data[key] = value;
    public bool Has(string key) => data.ContainsKey(key);
    public void Remove(string key) => data.Remove(key);

    public T Get<T>(string key, T fallback = default)
    {
        return data.TryGetValue(key, out object value) && value is T typed ? typed : fallback;
    }

    /// <summary>Shortcut for the flags most skills use: cancelled, recast, released.</summary>
    public bool Flag(string key) => Get(key, false);
}
