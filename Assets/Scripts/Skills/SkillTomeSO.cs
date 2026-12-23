using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// One subclass per skill. Holds all of the skill's data and logic.
///
/// <see cref="SkillManager"/> plays <see cref="FirstClip"/> on the player's Animator, and each keyframe calls
/// SkillManager.OnSkillAnimEvent with a <see cref="SkillEvents"/> name, which arrives here in <see cref="HandleEvent"/>.
///
/// A tome is a shared asset: never store per-cast state on it. Use the SkillManager's data (skillManager.Set / skillManager.Get).
/// </summary>
public abstract class SkillTomeSO : EquipmentSO
{
    [Header("Cost and cooldown")]
    [SerializeField] int resourceCost;
    [SerializeField] float cooldown;
    [Tooltip("More than 1: the skill holds this many charges, each recharging on its own after Cooldown seconds (Nourish, Snipe).")]
    [SerializeField] int charges = 1;
    [Tooltip("What the cost is paid in. None = free.")]
    [SerializeField] CombatResource combatResource;

    [Header("Damage")]
    [Tooltip("Changing this also sets the item sprite to that element's scroll (ElementSO.ScrollSprite).")]
    [SerializeField] ElementSO element;
    [SerializeField, HideInInspector] ElementSO spriteElement;   // the element the sprite was last filled for
    [Tooltip("Physical hits scale with the Attack stat, Magic hits with the Magic stat.")]
    [SerializeField] AttackType attackType;
    [SerializeField] AttackBaseData[] damageStaggerPairs;

    [Header("Animation")]
    [Tooltip("Animator state on the player that the cast starts with.")]
    [SerializeField] string firstClip;
    [Tooltip("Safety net: the cast is ended after this many seconds if no Recovery event arrives. 0 = no limit (looping skills).")]
    [SerializeField] float maxCastTime = 3;

    [Header("Effects")]
    [Tooltip("Plays on the caster while the skill is being cast (a short puff for instant skills).")]
    [SerializeField] GameObject castEffect;
    [Tooltip("Plays on every target this skill hits.")]
    [SerializeField] GameObject hitEffect;
    [Tooltip("Plays on the caster during the wind-up of the cast animation: builds up until the clip's first event, then bursts.")]
    [SerializeField] GameObject chargeEffect;
    [Tooltip("A puff of smoke for when the skill fizzles (no target, interrupted, put out...). Shared by every skill by default.")]
    [SerializeField] GameObject smokeEffect;
    [Tooltip("Icon in the player's buff row while this skill's buff is up. Empty = the tome's own sprite.")]
    [SerializeField] Sprite buffIcon;

    public int ResourceCost { get => resourceCost; }
    public float Cooldown { get => cooldown; }
    public int Charges => Mathf.Max(charges, 1);
    public bool UsesCharges => charges > 1;
    public CombatResource CombatResource { get => combatResource; }
    public ElementSO Element { get => element; }

#if UNITY_EDITOR
    /// <summary>Sets the item sprite to the element's scroll. Returns false if there is no element or it has no scroll.</summary>
    public bool MatchSpriteToElement()
    {
        spriteElement = element;
        Sprite scroll = element ? element.ScrollSprite : null;
        if (!scroll) return false;
        Sprite = scroll;
        return true;
    }

    // Runs when the tome is edited in the Inspector: a new element brings its scroll with it. Only on a change
    // (or an empty sprite), so a hand-picked sprite stays until the element is changed again.
    void OnValidate()
    {
        if (element != spriteElement || !Sprite) MatchSpriteToElement();
    }
#endif
    public AttackType AttackType => attackType;
    public AttackBaseData[] DamageStaggerPairs { get => damageStaggerPairs; }
    public string FirstClip => firstClip;
    /// <summary>Safety limit for one cast. Looping skills override this with their own duration.</summary>
    public virtual float MaxCastTime => maxCastTime;

    /// <summary>The hit at this index of <see cref="DamageStaggerPairs"/>, or an empty hit if there is none.</summary>
    public AttackBaseData HitData(int index = 0)
    {
        if (damageStaggerPairs == null || index < 0 || index >= damageStaggerPairs.Length) return default;
        return damageStaggerPairs[index];
    }

    /// <summary>Extra start condition on top of cooldown and cost (Execute: only against a stunned target).</summary>
    public virtual bool CanStart(SkillManager skillManager) => true;

    /// <summary>True for skills that can be started while Stunned (Defibrillate).</summary>
    public virtual bool UsableWhileStunned => false;

    /// <summary>
    /// True for skills the player keeps walking through (Barrage, Levitate, Warp). Every other skill roots the
    /// player's move input for the whole cast; skills that move the player themselves (Rush, Glide) still steer it.
    /// </summary>
    public virtual bool AllowsMovement => false;

    /// <summary>True for skills with no clip: the hotbar calls SkillManager.CastInstant (Lash).</summary>
    public virtual bool IsInstant => false;

    /// <summary>Runs every frame while this skill is casting (Glide steering).</summary>
    public virtual void UpdateCast(SkillManager skillManager) { }

    /// <summary>
    /// The skill key was pressed while this skill is NOT casting, before the cooldown check.
    /// Return true to use the press (Fortify upgrade B detonates its armor early).
    /// </summary>
    public virtual bool HandleExtraInput(SkillManager skillManager, int slot) => false;

    /// <summary>The whole effect of an instant skill, run inside a one-frame cast.</summary>
    public virtual void CastInstant(SkillManager skillManager) { }

    /// <summary>Runs right after an instant cast has ended, when attacks are unlocked again (Lash swings the weapon here).</summary>
    public virtual void AfterInstantCast(SkillManager skillManager) { }

    /// <summary>Runs whenever a cast of this skill ends, however it ended: a safe place to undo buffs and flags.</summary>
    public virtual void OnCastEnded(SkillManager skillManager) { }

    /// <summary>The tome was put in a hotbar slot (Vanish starts listening for dashes).</summary>
    public virtual void OnEquipped(HotbarManager hotbar, int slot) { }

    /// <summary>The tome left its hotbar slot.</summary>
    public virtual void OnUnequipped(HotbarManager hotbar, int slot) { }

    /// <summary>The cast switch: one case per <see cref="SkillEvents"/> name used by this skill's clips.</summary>
    public virtual void HandleEvent(SkillManager skillManager, string eventName)
    {
        Debug.LogWarning($"{name} has no case for the event \"{eventName}\".", this);
    }

    /// <summary>
    /// A hit is about to land on the player while this skill is casting. Change it in place, or return false
    /// to ignore it (Parry: negate a melee hit and remember the attacker).
    /// </summary>
    public virtual bool ModifyIncoming(SkillManager skillManager, ref AttackData hit) => true;

    /// <summary>The spawned-object switch: one case per event name in that object's own clips.</summary>
    public virtual void HandleObjectEvent(SkillObject skillObject, string eventName)
    {
        Debug.LogWarning($"{name} has no object case for the event \"{eventName}\".", this);
    }

    /// <summary>A spawned object's trigger touched something (waves, walls, zones that react on contact).</summary>
    public virtual void OnObjectHit(SkillObject skillObject, Collider2D other) { }

    /// <summary>
    /// A moving spawned object (projectile, wave) stopped: it hit a wall, ran out of pierce or reached its range.
    /// Runs before the object is released (Catapult's shatter, Wildfire's burning area, Bombard's meteor).
    /// </summary>
    public virtual void OnObjectImpact(SkillObject skillObject, Vector2 position) { }

    /// <summary>Runs every frame for each spawned object of this tome (summons that move, homing, contact checks).</summary>
    public virtual void UpdateObject(SkillObject skillObject) { }

    /// <summary>A spawned object's lifetime ran out. Default: remove it. Override to play a closing clip first (Fortify's burst).</summary>
    public virtual void OnObjectExpired(SkillObject skillObject)
    {
        if (skillObject is null) throw new System.ArgumentNullException(nameof(skillObject));
        skillObject.Release();
    }

    /// <summary>The skill key was pressed again while this skill is casting.</summary>
    public virtual void OnRecast(SkillManager skillManager) { }

    /// <summary>The skill key was released while this skill is casting.</summary>
    public virtual void OnRelease(SkillManager skillManager) { }

    /// <summary>Called once the cast ends. Static by default; skills with a variable cooldown override it.</summary>
    public virtual void SetCooldown(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.SetCooldown(this, cooldown);
    }

    // ---- Helpers for HandleEvent cases. Targeting lives in the Targets class. ----

    /// <summary>Per-cast key holding the damage dealt by the last Hit, after defense (for Lifesteal and Shackle).</summary>
    public const string DamageDealtKey = "damageDealt";

    /// <summary>
    /// Hits every target with this skill's element and damage type, scaled by the player's stats
    /// (same path as weapon hits). Stores the damage dealt for <see cref="Lifesteal"/>.
    /// </summary>
    protected HitResult Hit(SkillManager skillManager, IEnumerable<Collider2D> targets, AttackBaseData hit, Vector2? origin = null)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (targets == null) return default;
        List<Collider2D> list = targets as List<Collider2D> ?? new List<Collider2D>(targets);
        AttackData data = new (element, origin ?? skillManager.Position, hit.Damage, hit.Stagger, hit.Knockback, hit.DebuffData, skillManager.gameObject, attackType);
        HitResult result = skillManager.Player.DealDamage(list, data);
        skillManager.Set(DamageDealtKey, result.DamageDealt);
        if (hitEffect && result.Any) SpawnHitEffects(skillManager, list);
        return result;
    }

    const int MaxHitEffects = 6;

    void SpawnHitEffects(SkillManager skillManager, List<Collider2D> targets)
    {
        int spawned = 0;
        foreach (Collider2D target in targets)
        {
            if (!target || spawned >= MaxHitEffects) continue;
            SpawnVisual(skillManager, hitEffect, target.bounds.center, 0, 0.5f);
            spawned++;
        }
    }

    /// <summary>
    /// Starts this skill's cast effect on the caster. Clip skills keep it until the cast ends (SkillManager releases
    /// the returned object); instant skills get a short puff that removes itself, and null is returned.
    /// </summary>
    public SkillObject SpawnCastEffect(SkillManager skillManager, bool instant)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (!castEffect) return null;
        SkillObject effect = SpawnObject(skillManager, castEffect, skillManager.Position, 0, instant ? 0.6f : 0);
        effect.IsVisualOnly = true;
        effect.FollowCaster = true;
        return instant ? null : effect;
    }

    /// <summary>Kind of the spawned charge effect (see <see cref="StartCharge"/>).</summary>
    public const string ChargeKind = "charge";

    /// <summary>
    /// Starts the charge-up effect on the caster. SkillManager does this for every cast, over the wind-up of its
    /// first clip. fillSeconds &gt; 0 fills it over that time; 0 leaves it empty until <see cref="SetCharge"/>.
    /// End it with <see cref="EndCharge"/>; a charge still running when the cast ends is removed without a burst.
    /// </summary>
    public SkillCharge StartCharge(SkillManager skillManager, float fillSeconds = 0)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        EndCharge(skillManager, false);
        if (!chargeEffect) return null;
        SkillObject effect = SpawnObject(skillManager, chargeEffect, skillManager.Position);
        effect.IsVisualOnly = true;
        effect.FollowCaster = true;
        effect.Kind = ChargeKind;
        if (!effect.TryGetComponent(out SkillCharge charge)) return null;
        charge.Begin(fillSeconds);
        return charge;
    }

    /// <summary>Sets how full the running charge effect is (0 to 1).</summary>
    protected void SetCharge(SkillManager skillManager, float level)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject effect = skillManager.FindObject(this, ChargeKind);
        if (effect && effect.TryGetComponent(out SkillCharge charge)) charge.SetLevel(level);
    }

    /// <summary>Ends the running charge effect, with its release burst if burst is true. Does nothing if none is running.</summary>
    public void EndCharge(SkillManager skillManager, bool burst = true)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject effect = skillManager.FindObject(this, ChargeKind);
        if (!effect) return;
        if (effect.TryGetComponent(out SkillCharge charge)) charge.Finish(burst);
        else effect.Release();
    }

    /// <summary>Hits a single target. See <see cref="Hit(SkillManager, IEnumerable{Collider2D}, AttackBaseData, Vector2?)"/>.</summary>
    protected HitResult Hit(SkillManager skillManager, Collider2D target, AttackBaseData hit, Vector2? origin = null)
    {
        return target ? Hit(skillManager, new[] { target }, hit, origin) : default;
    }

    /// <summary>Heals the caster for a share of the damage dealt by the last Hit.</summary>
    protected void Lifesteal(SkillManager skillManager, float ratio)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        int amount = Mathf.RoundToInt(skillManager.Get(DamageDealtKey, 0) * ratio);
        if (amount > 0 && skillManager.TryGetComponent(out Health health)) health.Heal(amount);
    }

    /// <summary>Temporary stat change on the caster.</summary>
    protected void Buff(SkillManager skillManager, StatSO stat, float amount, float duration, BoostType boostType = BoostType.Percentage)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.Player.AddTemporaryBuff(stat, amount, duration, boostType);
        ShowBuff(skillManager, duration);
    }

    /// <summary>
    /// Shows this skill's icon in the player's buff row. duration 0 = until <see cref="HideBuff"/> (one HideBuff per
    /// call). Stat buffs (Buff, BuffWhile) already do this; call it for buffs that aren't stat changes (Vanish).
    /// </summary>
    protected void ShowBuff(SkillManager skillManager, float duration = 0)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.Player && skillManager.Player.Buffs) skillManager.Player.Buffs.Show(this, BuffIcon, duration);
    }

    /// <summary>The buff-row icon: the tome's Buff Icon, or its sprite if it has none.</summary>
    public Sprite BuffIcon => buffIcon ? buffIcon : Sprite;

    protected void HideBuff(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.Player && skillManager.Player.Buffs) skillManager.Player.Buffs.Hide(this);
    }

    /// <summary>Removes this skill's buff icon at once, however it was shown (timed or held).</summary>
    protected void ClearBuff(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.Player && skillManager.Player.Buffs) skillManager.Player.Buffs.Clear(this);
    }

    /// <summary>Adds a debuff (elemental status, stat debuff or control effect) to every target that can take one.</summary>
    protected void Apply(IEnumerable<Collider2D> targets, Debuff debuff, float duration, float strength)
    {
        if (targets == null || !debuff) return;
        float potency = Player.Current ? Player.Current.DisruptionPotency : 1;   // only the player uses tomes
        foreach (Collider2D target in targets)
            if (target && target.TryGetComponent(out DebuffManager manager)) manager.InflictDebuff(debuff, duration, strength, potency);
    }

    /// <summary>
    /// Spawns a prefab from this tome's own pool. Return it with PrefabPool.Release when it's done: it's
    /// deactivated and reused, and only destroyed when the tome is unequipped (SkillManager.DestroyEffects).
    /// </summary>
    protected GameObject Spawn(GameObject prefab, Vector2 position, float angle = 0)
    {
        return prefab ? PrefabPool.Get(prefab, position, Quaternion.Euler(0, 0, angle), null, this) : null;
    }

    /// <summary>
    /// Spawns a prefab that has the SkillObject component and hands it to this tome.
    /// lifetime 0 = until released by the tome.
    /// </summary>
    protected SkillObject SpawnObject(SkillManager skillManager, GameObject prefab, Vector2 position, float angle = 0, float lifetime = 0)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        // No prefab yet (no art): an invisible stand-in still runs the skill's logic, so skills work before their visuals exist.
        GameObject instance;
        if (prefab) instance = Spawn(prefab, position, angle);
        else
        {
            instance = new GameObject($"{name} (no prefab)");
            instance.transform.SetPositionAndRotation(position, Quaternion.Euler(0, 0, angle));
        }
        if (!instance.TryGetComponent(out SkillObject skillObject))
        {
            if (prefab) Debug.LogWarning($"{prefab.name} has no SkillObject component; add one so {name} can drive it.", prefab);
            skillObject = instance.AddComponent<SkillObject>();
        }
        skillObject.Initialize(this, skillManager, lifetime);
        skillManager.Register(skillObject);
        return skillObject;
    }

    /// <summary>
    /// Plays a clip on a spawned object; if the object has no Animator (no art yet), runs the event that clip
    /// would send right away, so the skill still works.
    /// </summary>
    protected void PlayOrRun(SkillObject skillObject, string clip, string eventName)
    {
        if (skillObject is null) throw new System.ArgumentNullException(nameof(skillObject));
        if (skillObject.TryGetComponent(out Animator _)) skillObject.Play(clip);
        else HandleObjectEvent(skillObject, eventName);
    }

    /// <summary>The live spawned object of this tome with this kind (the current armor, cloud, aura), or null.</summary>
    protected SkillObject FindObject(SkillManager skillManager, string kind)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return skillManager.FindObject(this, kind);
    }

    /// <summary>A purely visual prefab that removes itself after lifetime seconds. Does nothing without a prefab.</summary>
    protected void SpawnVisual(SkillManager skillManager, GameObject prefab, Vector2 position, float angle = 0, float lifetime = 1)
    {
        if (!prefab) return;
        SkillObject visual = SpawnObject(skillManager, prefab, position, angle, lifetime);
        if (visual) visual.IsVisualOnly = true;
    }

    /// <summary>
    /// Puffs the smoke effect at a point: the shared "it fizzled" visual. Scale it up or down for bigger or smaller
    /// skills. Does nothing if the tome has no smoke effect.
    /// </summary>
    protected void SpawnSmoke(SkillManager skillManager, Vector2 position, float scale = 1)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (!smokeEffect) return;
        SkillObject smoke = SpawnObject(skillManager, smokeEffect, position, 0, 1.6f);
        if (!smoke) return;
        smoke.IsVisualOnly = true;
        if (!Mathf.Approximately(scale, 1)) smoke.transform.localScale *= scale;
    }

    /// <summary>Hits targets from a spawned object: same scaling as the cast's hits, origin at the object.</summary>
    protected HitResult Hit(SkillObject skillObject, IEnumerable<Collider2D> targets, AttackBaseData hit)
    {
        if (!skillObject || !skillObject.Caster) return default;
        if (skillObject.IsSummon && skillObject.Caster.Player) hit = hit.Scaled(skillObject.Caster.Player.SummonDamageMultiplier);   // copy; tome data unchanged
        return Hit(skillObject.Caster, targets, hit, skillObject.Position);
    }

    protected HitResult Hit(SkillObject skillObject, Collider2D target, AttackBaseData hit)
    {
        return target ? Hit(skillObject, new[] { target }, hit) : default;
    }

    /// <summary>
    /// Launches a projectile: a SkillObject that flies along direction and reports each target it touches to
    /// OnObjectHit, then OnObjectImpact when it stops. pierce: targets it passes through (-1 = all).
    /// </summary>
    protected SkillObject Fire(SkillManager skillManager, GameObject prefab, Vector2 direction, float speed, float range,
        int pierce = 0, int bounces = 0, float radius = 0.5f, Vector2? from = null)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        Vector2 origin = from ?? skillManager.Position;
        direction = direction.sqrMagnitude > 0 ? direction.normalized : skillManager.AimDirection;
        SkillObject skillObject = SpawnObject(skillManager, prefab, origin, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        if (!skillObject) return null;
        skillObject.MakeProjectile(direction, speed, range, pierce, bounces, radius);
        return skillObject;
    }

    /// <summary>The hittable target closest to the cursor, within maxDistance of it (the "aim target").</summary>
    protected static Collider2D AimTarget(SkillManager skillManager, float maxDistance = 2.5f, float maxRangeFromSelf = 15f)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        List<Collider2D> nearest = Targets.Nearest(skillManager.AimPoint, 1, maxDistance, skillManager.transform);
        Collider2D target = nearest.Count > 0 ? nearest[0] : null;
        if (target && Vector2.Distance(skillManager.Position, target.transform.position) > maxRangeFromSelf) return null;
        return target;
    }

    /// <summary>A point ahead of the player in the aim direction.</summary>
    protected static Vector2 FrontOfSelf(SkillManager skillManager, float distance = 1.5f)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return skillManager.Position + skillManager.AimDirection * distance;
    }

    /// <summary>A buff kept until RemoveBuff: store the handle (in skillManager or on the object) to remove it later.</summary>
    protected StatBoost BuffWhile(SkillManager skillManager, StatSO stat, float amount, BoostType boostType = BoostType.Percentage)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        StatBoost buff = skillManager.Player.AddBuff(stat, amount, boostType);
        ShowBuff(skillManager);
        return buff;
    }

    protected void RemoveBuff(SkillManager skillManager, StatBoost buff)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.Player.RemoveBuff(buff)) HideBuff(skillManager);
    }

    /// <summary>Applies a configured debuff (asset, duration, strength) to every target.</summary>
    protected void Apply(IEnumerable<Collider2D> targets, DebuffData debuff)
    {
        Apply(targets, debuff.Debuff, debuff.Duration, debuff.Strength);
    }

    protected void Apply(Collider2D target, DebuffData debuff)
    {
        if (target) Apply(new[] { target }, debuff);
    }

    /// <summary>Applies a configured debuff to the player (Vulnerable after Eruption, Invisible from Vanish).</summary>
    protected void ApplyToSelf(SkillManager skillManager, DebuffData debuff)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (debuff.Debuff && skillManager.Player.DebuffManager) skillManager.Player.DebuffManager.InflictDebuff(debuff.Debuff, debuff.Duration, debuff.Strength);
    }

    /// <summary>Hittable targets for a per-tick or per-object hit list, as a reusable single-item list.</summary>
    protected static List<Collider2D> One(Collider2D target) => target ? new List<Collider2D> { target } : new List<Collider2D>();

    /// <summary>Knocks targets away from a point.</summary>
    protected void Push(IEnumerable<Collider2D> targets, Vector2 from, float force)
    {
        if (targets == null) return;
        foreach (Collider2D target in targets)
            if (target && target.TryGetComponent(out Movement movement)) movement.ApplyKnockback(from, force);
    }

    /// <summary>Pulls targets toward a point (knockback in reverse).</summary>
    protected void Pull(IEnumerable<Collider2D> targets, Vector2 toward, float force)
    {
        if (targets == null) return;
        foreach (Collider2D target in targets)
        {
            if (!target || !target.TryGetComponent(out Movement movement)) continue;
            Vector2 mirrored = 2 * (Vector2)target.transform.position - toward;   // push away from the mirror point = pull toward
            movement.ApplyKnockback(mirrored, force);
        }
    }

    /// <summary>Heals the caster. Returns the overflow: healing beyond max HP (Nourish).</summary>
    protected int HealSelf(SkillManager skillManager, int amount)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return skillManager.TryGetComponent(out Health health) ? health.HealWithOverflow(amount) : 0;
    }

    /// <summary>Gives the caster a shield that absorbs damage before HP.</summary>
    protected void Shield(SkillManager skillManager, int amount, float duration = 0)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.TryGetComponent(out Health health)) health.AddShield(amount, duration);
    }

    /// <summary>Spends a resource per tick (Glide, Levitate, Curse). Returns false when there isn't enough left.</summary>
    protected bool Drain(SkillManager skillManager, CombatResource resource, float amount)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return skillManager.Player.ConsumeResource(resource, amount);
    }

    /// <summary>Shortens every skill's remaining cooldown by a share (0.5 = halve).</summary>
    protected void ReduceCooldowns(SkillManager skillManager, float share)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        if (skillManager.Hotbar) skillManager.Hotbar.ReduceCooldowns(share);
    }

    /// <summary>Removes every debuff from the targets.</summary>
    protected void ClearDebuffs(IEnumerable<Collider2D> targets)
    {
        if (targets == null) return;
        foreach (Collider2D target in targets)
            if (target && target.TryGetComponent(out DebuffManager manager)) manager.ClearDebuffs();
    }

    /// <summary>Angle in degrees of the cast's aim, for rotating effects.</summary>
    protected static float AimAngle(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return Mathf.Atan2(skillManager.AimDirection.y, skillManager.AimDirection.x) * Mathf.Rad2Deg;
    }
}

public enum CombatResource { None, Mana, Soul, Adrenaline }

[Serializable]
public struct AttackBaseData
{
    [SerializeField] int damage, stagger;
    [SerializeField] float knockback;
    [SerializeField] DebuffData debuffData;

    public AttackBaseData(int damage, int stagger, float knockback = 0, DebuffData debuffData = new ())
    {
        this.damage = damage;
        this.stagger = stagger;
        this.knockback = knockback;
        this.debuffData = debuffData;
    }

    public int Damage { get => damage; }
    public int Stagger { get => stagger; }
    public float Knockback => knockback;
    public DebuffData DebuffData => debuffData;

    /// <summary>Per-cast copy with scaled damage and stagger. The tome's own data never changes.</summary>
    public AttackBaseData Scaled(float damageMultiplier, float staggerMultiplier = 1) =>
        new (Mathf.RoundToInt(damage * damageMultiplier), Mathf.RoundToInt(stagger * staggerMultiplier), knockback, debuffData);
}
