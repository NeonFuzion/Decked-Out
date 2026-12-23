using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class Player : Being, IHitModifier
{
    [Tooltip("Recalculates equipment stats (ScriptableObjects/Events/InventoryUpdated).")]
    [SerializeField] VoidEventChannelSO inventoryUpdated;
    [Tooltip("Sprinting only works out of combat (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [Tooltip("Raised once per kill the player lands (ScriptableObjects/Events/Kill).")]
    [SerializeField] AttackDataEventChannelSO kill;
    [SerializeField] float baseResourceRegen, perfectDodgeResourceGain, perfectDodgeDuration;
    [SerializeField] Transform sprite, dashCount;
    [Tooltip("The character this player plays as (base stats and look). Found among the children if empty.")]
    [SerializeField] Character character;
    [Tooltip("Extra move speed while sprinting (hold Dash out of combat). 0.6 = +60%.")]
    [SerializeField] float sprintSpeedBonus = 0.6f;
    [Tooltip("How quickly the player turns when a skill steers them (Glide): 1 = normal, 0.5 = half as fast.")]
    [SerializeField] float turnSpeed = 1f;
    [Tooltip("Every stat, with slots for the ones this script reads (ScriptableObjects/Enums/Stat/StatRegistry).")]
    [SerializeField] StatRegistrySO statRegistry;
    [SerializeField] UnityEvent<float> onManaChanged;
    [SerializeField] UnityEvent<int, bool> onDamageInflicted;

    Dictionary<StatSO, float> resetStats, baseStats, percentageStats, flatStats;
    List<StatBoost> temporaryPercentBuffs, temporaryFlatBuffs;

    int dashSpdMulti, dashCharges;
    float baseSpeed, curDashTime, dashChargeTime, curDashChargeTime, currentMana, perfectDodgeProgress;
    float currentSoul, currentAdrenaline;
    bool dashing;
    int attackLocks, regenPauses, flyingCount;
    float nextAttackDamageMultiplier = 1, nextAttackStaggerMultiplier = 1;
    bool hasNextAttackBonus;

    Vector2 direction;
    Animator animator;
    Movement movementScript;
    Health health;
    SpriteRenderer spriteRenderer;
    Inventory inventory;
    SkillManager skillManager;
    DebuffManager debuffManager;
    PlayerBuffs buffs;
    HitReceiver hitReceiver;
    EquipmentEffectsManager equipmentEffects;

    /// <summary>Raised when a dash starts.</summary>
    public event Action Dashed;
    /// <summary>Raised after the player takes a hit, with the hit and what it did (attacker, element, type, damage).</summary>
    public event Action<AttackData, HitResult> DamageTaken;
    /// <summary>Raised after the player's hit (weapon or skill) lands on at least one target, with the total it did.</summary>
    public event Action<AttackData, HitResult> DamageDealt;

    public Vector2 Movement { get; set; }
    /// <summary>Every stat, and the ones skills and equipment effects buff by name (Stats.MoveSpeed, ...).</summary>
    public StatRegistrySO Stats => statRegistry;
    public SkillManager SkillManager => skillManager;
    public Character Character => character;
    /// <summary>The character's dash strength (1 if there is no character).</summary>
    public float DashStrength => character ? character.DashStrength : 1;
    public bool IsDashing => dashing;
    public DebuffManager DebuffManager => debuffManager;
    /// <summary>Buffs shown on the HUD (skills and consumables add to it).</summary>
    public PlayerBuffs Buffs => buffs;
    /// <summary>False while attacks are locked (Warp), or the player is Stunned or Disarmed.</summary>
    public bool CanAttack => attackLocks == 0 && !(debuffManager && debuffManager.IsDisarmed);
    /// <summary>False while Stunned.</summary>
    public bool CanUseSkills => !(debuffManager && debuffManager.IsStunned);
    /// <summary>Flying: melee hits miss (Levitate).</summary>
    public bool IsFlying => flyingCount > 0;
    public bool RegenPaused => regenPauses > 0;

    /// <summary>The player in the scene (there is only ever one). Set in Awake.</summary>
    public static Player Current { get; private set; }

    /// <summary>
    /// Disruption Affinity as a multiplier. The stat is a percentage (0 at base, 0.5 = +50%), so this is 1 + the
    /// stat: 1 at base, 1.5 at +50%. Strengthens elemental status effects the player inflicts (each in its own
    /// way, see Debuff.Disrupt) and the status-based part of Disruption Attacks (DisruptionAttackSO).
    /// </summary>
    public float DisruptionPotency =>
        Mathf.Max(1 + CalculateStat(statRegistry.DisruptionAffinity), 0.1f);

    /// <summary>
    /// The Stagger Multiplier stat (1 at base). Besides scaling stagger dealt, it scales the damage of the hit an
    /// enemy takes when its stagger bar breaks, and of every hit on an enemy that is staggered or stunned.
    /// </summary>
    public float StaggerMultiplier => Mathf.Max(CalculateStat(statRegistry.StaggerMultiplier), 0);

    /// <summary>Multiplier for damage dealt by summons (SkillObject.IsSummon) from the Summon Damage Bonus stat: 1.2 at +20%.</summary>
    public float SummonDamageMultiplier => Mathf.Max(1 + CalculateStat(statRegistry.SummonDamageBonus), 0);

    /// <summary>Stagger Multiplier of whoever caused an effect: the player's, or 1 (no change) for anything else.</summary>
    public static float StaggerMultiplierOf(GameObject source)
    {
        if (!source || !source.TryGetComponent(out Player player) || player.resetStats == null) return 1;
        return player.StaggerMultiplier;
    }

    /// <summary>Disruption potency of whoever caused an effect: the player's, or 1 (no change) for anything else.</summary>
    public static float PotencyOf(GameObject source)
    {
        if (!source || !source.TryGetComponent(out Player player) || player.resetStats == null) return 1;
        return player.DisruptionPotency;
    }
    /// <summary>Multiplier for weapon animation speed from the AttackSpeed stat.</summary>
    public float AttackSpeedMultiplier => Mathf.Max(1 + CalculateStat(statRegistry.AttackSpeed), 0.1f);
    /// <summary>How quickly the player turns while a skill steers (Glide): the turnSpeed field times any modifiers.</summary>
    public float TurnSpeed => Mathf.Max(turnSpeed * turnSpeedModifier, 0.05f);

    float turnSpeedModifier = 1;

    /// <summary>Multiplies turn speed until removed with the same value (Glide: 0.67 turns a third slower).</summary>
    public void AddTurnSpeedModifier(float multiplier)
    {
        if (multiplier <= 0) throw new ArgumentOutOfRangeException(nameof(multiplier));
        turnSpeedModifier *= multiplier;
    }

    public void RemoveTurnSpeedModifier(float multiplier)
    {
        if (multiplier <= 0) throw new ArgumentOutOfRangeException(nameof(multiplier));
        turnSpeedModifier /= multiplier;
    }
    public float CurrentMana => currentMana;
    public float MaxMana => CalculateStat(statRegistry.Mana);
    public float CurrentSoul => currentSoul;
    public float CurrentAdrenaline => currentAdrenaline;

    // Start is called before the first frame update
    void Start()
    {
        BeingType = BeingType.Friendly;
        health?.Initialize((int)ValueIn(resetStats, statRegistry.Health), (int)ValueIn(resetStats, statRegistry.Defense));
        RefreshDefense();

        hitReceiver = HitReceiver.Of(this);
        if (hitReceiver) hitReceiver.Received += OnHitReceived;
        if (!TryGetComponent(out equipmentEffects)) equipmentEffects = FindAnyObjectByType<EquipmentEffectsManager>();
    }

    private void Awake()
    {
        if (!statRegistry) throw new InvalidOperationException($"{name}: Stat Registry is not assigned (run Tools/Decked-Out/Migrate Enums To Assets).");
        Current = this;
        dashSpdMulti = 3;
        curDashTime = 0;
        dashCharges = 3;
        dashChargeTime = 0.75f;
        perfectDodgeProgress = -1;
        curDashChargeTime = 0;
        dashing = false;

        inventory = GetComponent<Inventory>();
        temporaryFlatBuffs = new ();
        temporaryPercentBuffs = new ();

        character = character ? character : GetComponentInChildren<Character>();
        resetStats = character ? character.BuildStats(statRegistry) : statRegistry.DefaultValues();

        ResetStats();
        SetMana(CalculateStat(statRegistry.Mana));

        spriteRenderer = character ? character.SpriteRenderer : sprite.GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        movementScript = GetComponent<Movement>();
        health = GetComponent<Health>();
        if (!TryGetComponent(out skillManager)) skillManager = gameObject.AddComponent<SkillManager>();
        if (!TryGetComponent(out debuffManager)) debuffManager = gameObject.AddComponent<DebuffManager>();
        if (!TryGetComponent(out buffs)) buffs = gameObject.AddComponent<PlayerBuffs>();

        animator.SetFloat("MoveSpeed", movementScript.MovementSpeed / 5);
        baseSpeed = movementScript.MovementSpeed;
        
        inventoryUpdated.Subscribe(UpdateEquipmentStats);
    }

    // Update is called once per frame
    void Update()
    {
        if (Time.timeScale == 0) return;
        if (direction.x != 0) spriteRenderer.flipX = direction.x > 0;

        HandleDash();
        HandleMana();
        movementScript.SetSpeedMultiplier(1 + CalculateStat(statRegistry.MoveSpeed) + (IsSprinting ? sprintSpeedBonus : 0));
    }

    bool sprintHeld;

    /// <summary>Sprint is held (Space) and there's no fight going on. Combat cancels it at once.</summary>
    public bool IsSprinting => sprintHeld && !(combatState && combatState.InCombat);

    /// <summary>Dash held / released out of combat, from PlayerInputManager.</summary>
    public void SetSprinting(bool held) => sprintHeld = held;

    void FixedUpdate()
    {
        direction = Movement;
        if (skillManager && skillManager.MovementOverridden) return;   // the skill steers
        movementScript.SetMovementDirection(Movement);
    }

    IEnumerator BuffCoroutine(StatBoost boost, BoostType boostType, float duration)
    {
        List<StatBoost> boostList = boostType == BoostType.Percentage ? temporaryPercentBuffs : temporaryFlatBuffs;
        boostList.Add(boost);
        if (boost.Stat == statRegistry.Defense) RefreshDefense();
        yield return new WaitForSeconds(duration);
        boostList.Remove(boost);
        if (boost.Stat == statRegistry.Defense) RefreshDefense();
    }

    float GetTemporaryBuff(StatSO stat, BoostType boostType)
    {
        List<StatBoost> buffList = boostType == BoostType.Percentage ? temporaryPercentBuffs : temporaryFlatBuffs;
        return buffList.Sum(buff => buff.Stat == stat ? buff.Amount : 0);
    }

    void ToggleDash()
    {
        health.ToggleDashInvincibility();
        dashing = !dashing;
        movementScript.IncrementSpeed((dashing ? 1 : -1) * (dashSpdMulti - 1) * baseSpeed);

        if (dashing) return;
        perfectDodgeProgress = -1;
        Time.timeScale = 1;
    }

    void ResetStats()
    {
        percentageStats = statRegistry.ZeroValues();
        baseStats = statRegistry.ZeroValues();
        flatStats = statRegistry.ZeroValues();
        // Temporary buffs are kept: this runs on every inventory change, and clearing them here silently
        // ended active skill and potion buffs (armor, speed) whenever an item was picked up or moved.
    }

    /// <summary>A stat's current value: base, armor, equipment effects and buffs. 0 for a null stat (no bonus stat).</summary>
    float CalculateStat(StatSO stat)
    {
        if (!stat) return 0;
        float percentage = ValueIn(percentageStats, stat) + GetTemporaryBuff(stat, BoostType.Percentage);
        if (stat.IsPercentage) return ValueIn(resetStats, stat) + percentage;
        return (ValueIn(resetStats, stat) + ValueIn(baseStats, stat)) * (1 + percentage) + ValueIn(flatStats, stat) + GetTemporaryBuff(stat, BoostType.Flat);
    }

    /// <summary>A stat's entry in one of the tables, or 0 for a stat the registry doesn't list.</summary>
    static float ValueIn(Dictionary<StatSO, float> table, StatSO stat) => table.TryGetValue(stat, out float value) ? value : 0;

    void OnDestroy()
    {
        if (Current == this) Current = null;
        if (inventoryUpdated) inventoryUpdated.Unsubscribe(UpdateEquipmentStats);
        if (hitReceiver) hitReceiver.Received -= OnHitReceived;
    }

    void OnHitReceived(AttackData data, HitResult result)
    {
        DamageTaken?.Invoke(data, result);
        if (equipmentEffects) equipmentEffects.InvokeOnDamageTaken(data, result);
    }

    /// <summary>Incoming hits: Flying dodges melee, Physical/Magic Protection reduce damage of that type.</summary>
    public bool ModifyIncoming(ref AttackData data)
    {
        if (IsFlying && !data.IsRanged) return false;

        StatSO protectionStat = data.AttackType == AttackType.Magic ? statRegistry.MagicProtection : statRegistry.PhysicalProtection;
        float protection = Mathf.Clamp(CalculateStat(protectionStat), -1, 0.95f);
        if (protection != 0) data = data.WithDamage(Mathf.RoundToInt(data.Damage * (1 - protection)));
        return true;
    }

    // ---- Locks used by skills (Warp, Levitate). Each "on" needs a matching "off". ----

    public void LockAttacks(bool locked) => attackLocks = Mathf.Max(attackLocks + (locked ? 1 : -1), 0);

    public void SetFlying(bool flying) => flyingCount = Mathf.Max(flyingCount + (flying ? 1 : -1), 0);

    /// <summary>Pauses (true) or resumes (false) Mana regeneration and all healing.</summary>
    public void PauseRegen(bool paused)
    {
        regenPauses = Mathf.Max(regenPauses + (paused ? 1 : -1), 0);
        if (health) health.BlockHealing(paused);
    }

    /// <summary>The next attack that hits (weapon or skill) gets these multipliers, then the bonus is used up (Warp).</summary>
    public void SetNextAttackBonus(float damageMultiplier, float staggerMultiplier)
    {
        nextAttackDamageMultiplier = damageMultiplier;
        nextAttackStaggerMultiplier = staggerMultiplier;
        hasNextAttackBonus = true;
    }

    /// <summary>
    /// Scales an outgoing hit by the player's stats:
    /// damage x (Attack or Magic / its base value) x (1 + element damage bonus),
    /// stagger x StaggerMultiplier, and DefensePenetration carried to the target's Health.
    /// At base stats a hit deals exactly the damage listed on the weapon or skill.
    /// </summary>
    public AttackData ModifyOutgoing(AttackData attackData)
    {
        StatSO scalingStat = attackData.AttackType == AttackType.Magic ? statRegistry.Magic : statRegistry.Attack;
        float statMultiplier = CalculateStat(scalingStat) / Mathf.Max(ValueIn(resetStats, scalingStat), 1);
        float elementMultiplier = 1 + CalculateStat(attackData.Element ? attackData.Element.DamageBonusStat : null);

        float damageBonus = Mathf.Max(1 + CalculateStat(statRegistry.DamageBonus), 0);

        int damage = Mathf.RoundToInt(attackData.Damage * statMultiplier * Mathf.Max(elementMultiplier, 0) * damageBonus);
        int staggerDamage = Mathf.RoundToInt(attackData.Stagger * CalculateStat(statRegistry.StaggerMultiplier));
        if (hasNextAttackBonus)
        {
            damage = Mathf.RoundToInt(damage * nextAttackDamageMultiplier);
            staggerDamage = Mathf.RoundToInt(staggerDamage * nextAttackStaggerMultiplier);
        }
        return attackData.With(damage, staggerDamage)
            .WithAttacker(gameObject)
            .WithDefensePenetration(CalculateStat(statRegistry.DefensePenetration));
    }

    /// <summary>Pushes the Defense stat (base + armor + buffs) to Health, which applies it to incoming hits.</summary>
    void RefreshDefense()
    {
        if (health) health.SetDefense(Mathf.RoundToInt(CalculateStat(statRegistry.Defense)));
    }

    /// <summary>
    /// Sends a hit, already built, to every hittable collider except the player.
    /// Scales it by the player's stats first. Returns how many targets it landed on and the damage dealt after defense.
    /// </summary>
    public HitResult DealDamage(IEnumerable<Collider2D> colliders, AttackData attackData)
    {
        AttackData outgoing = ModifyOutgoing(attackData);
        HitResult total = default;
        HashSet<HitReceiver> alreadyHit = new ();

        foreach (Collider2D collider in colliders)
        {
            if (!collider || collider.transform.IsChildOf(transform)) continue;

            HitReceiver receiver = HitReceiver.Of(collider);
            if (!receiver || !alreadyHit.Add(receiver)) continue;

            total = total.Add(receiver.ReceiveHitDetailed(outgoing));
        }

        if (total.Any)
        {
            hasNextAttackBonus = false;   // used up by the first attack that lands
            DamageDealt?.Invoke(outgoing, total);
            if (equipmentEffects) equipmentEffects.InvokeOnDamageDealt(outgoing, total);
        }
        // Kills after "damage dealt", so on-kill buffs (Killing Streak) apply to the NEXT attack
        // instead of being cleared by the hit that earned them.
        for (int i = 0; i < total.Kills; i++) kill.Raise(outgoing);
        return total;
    }


    void HandleDash()
    {
        curDashTime -= Time.deltaTime;

        if (perfectDodgeProgress >= 0 && perfectDodgeProgress <= 1)
        {
            perfectDodgeProgress += Time.deltaTime / perfectDodgeDuration;
            
            if (perfectDodgeProgress > 1)
            {
                Time.timeScale = 1;
                perfectDodgeProgress = -1;
            }
        }

        if (dashing) return;
        bool casting = skillManager && skillManager.IsCasting;
        if (!casting) animator.CrossFade("Player" + (direction.magnitude == 0 ? "Idle" : "Walk"), 0, 0);

        if (dashCharges >= 3) return;
        if (curDashChargeTime > 0)
        {
            curDashChargeTime -= Time.deltaTime;
        }
        else
        {
            dashCount.GetChild(dashCharges).gameObject.SetActive(true);
            dashCharges++;
            curDashChargeTime = dashChargeTime;
        }
    }

    void HandleMana()
    {
        if (RegenPaused) return;
        if (currentMana >= CalculateStat(statRegistry.Mana)) return;
        float manaRegenRate = 1 + CalculateStat(statRegistry.ManaRegen) / 100;
        ReplenishMana(baseResourceRegen * manaRegenRate * Time.deltaTime);
    }

    /// <summary>The stats screen text: every stat in registry order, with its display name and current value.</summary>
    public string GetStats()
    {
        string output = "Stats: ";
        foreach (StatSO stat in statRegistry.All)
            if (stat) output += $"<br>{stat.DisplayName}: {stat.FormatAmount(CalculateStat(stat))}";
        return output;
    }

    public void IncrementMana(float amount)
    {
        SetMana(currentMana + amount);
    }

    public void SetMana(float amount)
    {
        float maxMana = CalculateStat(statRegistry.Mana);
        currentMana = Mathf.Clamp(amount, 0, maxMana);
        onManaChanged?.Invoke(currentMana / maxMana);
    }

    public void OnDash()
    {
        if (dashing) return;
        if (skillManager && skillManager.IsCasting) return;   // a dash would cut the skill clip and its keyframes
        if (movementScript.IsLocked) return;                  // stunned or rooted
        if (dashCharges <= 0) return;
        dashCharges--;
        dashCount.GetChild(dashCharges).gameObject.SetActive(false);
        animator.CrossFade("PlayerDash" + (direction.x > 0 ? "Right" : "Left"), 0, 0);
        Dashed?.Invoke();
        if (equipmentEffects) equipmentEffects.InvokeOnDash();
    }

    public void OnDeath()
    {
        gameObject.SetActive(false);
    }

    public void OnPerfectDodge()
    {
        if (!dashing) return;
        if (!health.IsInvincible) return;
        float manaRegenRate = 1 + CalculateStat(statRegistry.ManaRegen) / 100;
        IncrementMana(perfectDodgeResourceGain * manaRegenRate);
        perfectDodgeProgress = 0;
    }

    public void UpdateEquipmentStats()
    {
        ResetStats();
        for (int i = 0; i < inventory.GetEquipmentCount(); i++)
        {
            Equipment equipInst = inventory.GetEquipmentAtIndex(i);

            if (equipInst == null) continue;
            ArmorSO armor = equipInst.EquipmentSO as ArmorSO;

            if (armor == null) continue;
            baseStats[statRegistry.Defense] = ValueIn(baseStats, statRegistry.Defense) + armor.Defense;

            foreach (StatBoost substat in armor.Substats)
            {
                float amount = substat.Amount;
                StatSO stat = substat.Stat;
                if (!stat) continue;   // an armor substat with no stat picked
                BoostType boostType = stat.IsPercentage ? BoostType.Percentage : BoostType.Flat;
                IncrementStat(stat, amount, boostType);
            }
        }
        RefreshDefense();
        RefreshMaxHealth();
        SetMana(currentMana);   // re-clamps to the new max and redraws the bar
    }

    /// <summary>Pushes the Health stat (base + armor) to Health as its max HP.</summary>
    void RefreshMaxHealth()
    {
        if (health && health.MaxHP > 0) health.SetMaxHP(Mathf.RoundToInt(CalculateStat(statRegistry.Health)));
    }

    public void IncrementStat(StatSO stat, float amount, BoostType boostType)
    {
        if (!stat) throw new ArgumentNullException(nameof(stat));
        Dictionary<StatSO, float> table = boostType == BoostType.Flat ? flatStats : percentageStats;
        table[stat] = ValueIn(table, stat) + amount;
        if (stat == statRegistry.Defense) RefreshDefense();
        if (stat == statRegistry.Health) RefreshMaxHealth();
    }

    public bool ConsumeMana(float amount)
    {
        if (amount > currentMana) return false;
        IncrementMana(-amount);
        return true;
    }

    public void ReplenishMana(float amount)
    {
        IncrementMana(amount);
    }

    /// <summary>Max Soul and Adrenaline. Placeholder until they get stats and UI of their own.</summary>
    public const float MaxSecondaryResource = 100;

    /// <summary>Spends a skill's cost. Returns false (spending nothing) if there isn't enough.</summary>
    public bool ConsumeResource(CombatResource resource, float amount)
    {
        if (amount <= 0) return true;
        switch (resource)
        {
            case CombatResource.None: return true;
            case CombatResource.Mana: return ConsumeMana(amount);
            case CombatResource.Soul:
                if (amount > currentSoul) return false;
                currentSoul -= amount;
                return true;
            case CombatResource.Adrenaline:
                if (amount > currentAdrenaline) return false;
                currentAdrenaline -= amount;
                return true;
            default: return false;
        }
    }

    /// <summary>Adds (or with a negative amount, drains) a resource, clamped to its max.</summary>
    public void IncrementResource(CombatResource resource, float amount)
    {
        switch (resource)
        {
            case CombatResource.Mana: IncrementMana(amount); break;
            case CombatResource.Soul: currentSoul = Mathf.Clamp(currentSoul + amount, 0, MaxSecondaryResource); break;
            case CombatResource.Adrenaline: currentAdrenaline = Mathf.Clamp(currentAdrenaline + amount, 0, MaxSecondaryResource); break;
        }
    }

    public float GetResource(CombatResource resource) => resource switch
    {
        CombatResource.Mana => currentMana,
        CombatResource.Soul => currentSoul,
        CombatResource.Adrenaline => currentAdrenaline,
        _ => 0,
    };

    public void AddTemporaryBuff(StatSO stat, float amount, float duration, BoostType boostType)
    {
        if (!stat) throw new ArgumentNullException(nameof(stat));
        StatBoost buff = new (stat, amount);
        StartCoroutine(BuffCoroutine(buff, boostType, duration));
    }

    /// <summary>A buff with no duration, kept until RemoveBuff ("while the armor is active"). Returns the handle to remove it.</summary>
    public StatBoost AddBuff(StatSO stat, float amount, BoostType boostType = BoostType.Percentage)
    {
        if (!stat) throw new ArgumentNullException(nameof(stat));
        StatBoost buff = new (stat, amount);
        (boostType == BoostType.Percentage ? temporaryPercentBuffs : temporaryFlatBuffs).Add(buff);
        if (stat == statRegistry.Defense) RefreshDefense();
        return buff;
    }

    /// <summary>Ends a buff from AddBuff. Returns false if it wasn't active (already removed, or null).</summary>
    public bool RemoveBuff(StatBoost buff)
    {
        if (buff == null) return false;
        bool removed = temporaryPercentBuffs.Remove(buff) | temporaryFlatBuffs.Remove(buff);
        if (removed && buff.Stat == statRegistry.Defense) RefreshDefense();
        return removed;
    }
}

public enum BoostType { Percentage, Flat }

/// <summary>Physical hits scale with the Attack stat, Magic hits with the Magic stat.</summary>
public enum AttackType { Physical, Magic }

public struct AttackData
{
    ElementSO element;
    AttackType attackType;
    Vector2 origin;
    DebuffData debuffData;
    int damage, stagger;
    float knockback, defensePenetration;
    bool isRanged;
    GameObject attacker;

    public AttackData(ElementSO element, Vector2 origin, int damage, int stagger, float knockback, DebuffData debuffData = new (), GameObject attacker = null, AttackType attackType = AttackType.Physical, float defensePenetration = 0, bool isRanged = false)
    {
        this.element = element;
        this.attackType = attackType;
        this.origin = origin;
        this.debuffData = debuffData;
        this.damage = damage;
        this.stagger = stagger;
        this.knockback = knockback;
        this.attacker = attacker;
        this.defensePenetration = defensePenetration;
        this.isRanged = isRanged;
    }

    /// <summary>Who dealt the hit (null if unknown). Needed for lifesteal, Reroute, Infected and on-hit effects.</summary>
    public GameObject Attacker => attacker;

    /// <summary>Copy with new damage and stagger, everything else unchanged.</summary>
    public AttackData With(int damage, int stagger) => new (element, origin, damage, stagger, knockback, debuffData, attacker, attackType, defensePenetration, isRanged);

    /// <summary>Copy with new damage, everything else unchanged.</summary>
    public AttackData WithDamage(int damage) => With(damage, stagger);

    /// <summary>Copy with the attacker set, everything else unchanged.</summary>
    public AttackData WithAttacker(GameObject attacker) => new (element, origin, damage, stagger, knockback, debuffData, attacker, attackType, defensePenetration, isRanged);

    /// <summary>Copy with the share of the target's defense to ignore (0 to 1), everything else unchanged.</summary>
    public AttackData WithDefensePenetration(float defensePenetration) => new (element, origin, damage, stagger, knockback, debuffData, attacker, attackType, Mathf.Clamp01(defensePenetration), isRanged);

    /// <summary>Element of the hit. Null = untyped (white damage numbers, no element bonus).</summary>
    public ElementSO Element { get => element; }
    public AttackType AttackType => attackType;
    public Vector2 Origin { get => origin; }
    public DebuffData DebuffData => debuffData;
    public int Damage { get => damage; }
    public int Stagger { get => stagger; }
    public float Knockback { get => knockback; }
    /// <summary>Share of the target's defense this hit ignores, 0 to 1.</summary>
    public float DefensePenetration => defensePenetration;
    /// <summary>Projectiles, beams and lasers. False for melee and contact hits (Flying dodges those, Parry blocks those).</summary>
    public bool IsRanged => isRanged;
}
