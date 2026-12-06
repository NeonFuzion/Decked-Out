using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class Player : Being, IHitModifier
{
    [SerializeField] float baseResourceRegen, perfectDodgeResourceGain, perfectDodgeTimeScale, perfectDodgeDuration;
    [SerializeField] AnimationCurve slowCurve;
    [SerializeField] Transform sprite, dashCount;
    [Tooltip("The character this player plays as (base stats and look). Found among the children if empty.")]
    [SerializeField] Character character;
    [SerializeField] UnityEvent<float> onManaChanged;
    [SerializeField] UnityEvent<int, bool> onDamageInflicted;

    Dictionary<PlayerStat, float> resetStats, baseStats, percentageStats, flatStats;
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
    HitReceiver hitReceiver;
    EquipmentEffectsManager equipmentEffects;

    /// <summary>Raised when a dash starts.</summary>
    public event Action Dashed;
    /// <summary>Raised after the player takes a hit, with the hit and what it did (attacker, element, type, damage).</summary>
    public event Action<AttackData, HitResult> DamageTaken;
    /// <summary>Raised after the player's hit (weapon or skill) lands on at least one target, with the total it did.</summary>
    public event Action<AttackData, HitResult> DamageDealt;

    public Vector2 Movement { get; set; }
    public SkillManager SkillManager => skillManager;
    public Character Character => character;
    /// <summary>The character's dash strength (1 if there is no character).</summary>
    public float DashStrength => character ? character.DashStrength : 1;
    public bool IsDashing => dashing;
    public DebuffManager DebuffManager => debuffManager;
    /// <summary>False while attacks are locked (Warp), or the player is Stunned or Disarmed.</summary>
    public bool CanAttack => attackLocks == 0 && !(debuffManager && debuffManager.IsDisarmed);
    /// <summary>False while Stunned.</summary>
    public bool CanUseSkills => !(debuffManager && debuffManager.IsStunned);
    /// <summary>Flying: melee hits miss (Levitate).</summary>
    public bool IsFlying => flyingCount > 0;
    public bool RegenPaused => regenPauses > 0;
    /// <summary>Multiplier for weapon animation speed from the AttackSpeed stat.</summary>
    public float AttackSpeedMultiplier => Mathf.Max(1 + CalculateStat(PlayerStat.AttackSpeed), 0.1f);
    /// <summary>Multiplier for how long turning takes while a skill steers (Glide).</summary>
    public float TurnTimeMultiplier => Mathf.Max(1 + CalculateStat(PlayerStat.TurnTime), 0.1f);
    public float CurrentMana => currentMana;
    public float MaxMana => CalculateStat(PlayerStat.Mana);
    public float CurrentSoul => currentSoul;
    public float CurrentAdrenaline => currentAdrenaline;

    // Start is called before the first frame update
    void Start()
    {
        BeingType = BeingType.Friendly;
        health?.Initialize((int)resetStats[PlayerStat.Health], (int)resetStats[PlayerStat.Defense]);
        RefreshDefense();

        hitReceiver = HitReceiver.Of(this);
        if (hitReceiver) hitReceiver.Received += OnHitReceived;
        if (!TryGetComponent(out equipmentEffects)) equipmentEffects = FindAnyObjectByType<EquipmentEffectsManager>();
    }

    private void Awake()
    {
        dashSpdMulti = 3;
        curDashTime = 0;
        dashCharges = 3;
        dashChargeTime = 0.75f;
        perfectDodgeProgress = -1;
        curDashChargeTime = 0;
        dashing = false;

        inventory = Inventory.Instance;
        temporaryFlatBuffs = new ();
        temporaryPercentBuffs = new ();

        character = character ? character : GetComponentInChildren<Character>();
        resetStats = character ? character.BuildStats() : Character.DefaultStats();

        ResetStats();
        SetMana(CalculateStat(PlayerStat.Mana));

        spriteRenderer = character ? character.SpriteRenderer : sprite.GetComponent<SpriteRenderer>();
        animator = GetComponent<Animator>();
        movementScript = GetComponent<Movement>();
        health = GetComponent<Health>();
        if (!TryGetComponent(out skillManager)) skillManager = gameObject.AddComponent<SkillManager>();
        if (!TryGetComponent(out debuffManager)) debuffManager = gameObject.AddComponent<DebuffManager>();

        animator.SetFloat("MoveSpeed", movementScript.MovementSpeed / 5);
        baseSpeed = movementScript.MovementSpeed;
        
        EventManager.OnInventoryUpdated.AddListener(UpdateEquipmentStats);
    }

    // Update is called once per frame
    void Update()
    {
        if (Time.timeScale == 0) return;
        if (direction.x != 0) spriteRenderer.flipX = direction.x > 0;

        HandleDash();
        HandleMana();
        movementScript.SetSpeedMultiplier(1 + CalculateStat(PlayerStat.MoveSpeed));
    }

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
        if (boost.Stat == PlayerStat.Defense) RefreshDefense();
        yield return new WaitForSeconds(duration);
        boostList.Remove(boost);
        if (boost.Stat == PlayerStat.Defense) RefreshDefense();
    }

    float GetTemporaryBuff(PlayerStat playerStat, BoostType boostType)
    {
        List<StatBoost> buffList = boostType == BoostType.Percentage ? temporaryPercentBuffs : temporaryFlatBuffs;
        return buffList.Sum(buff => buff.Stat == playerStat ? buff.Amount : 0);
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
        percentageStats = GetEmptyStats();
        baseStats = GetEmptyStats();
        flatStats = GetEmptyStats();

        temporaryPercentBuffs.Clear();
        temporaryFlatBuffs.Clear();
    }

    float CalculateStat(PlayerStat stat)
    {
        if (stat == PlayerStat.None) return 0;
        if (Stats.IsPercentage(stat)) return resetStats[stat] + percentageStats[stat] + GetTemporaryBuff(stat, BoostType.Percentage);
        else return (resetStats[stat] + baseStats[stat]) * (1 + percentageStats[stat] + GetTemporaryBuff(stat, BoostType.Percentage)) + flatStats[stat] + GetTemporaryBuff(stat, BoostType.Flat);
    }

    void OnDestroy()
    {
        EventManager.OnInventoryUpdated.RemoveListener(UpdateEquipmentStats);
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

        PlayerStat protectionStat = data.AttackType == AttackType.Magic ? PlayerStat.MagicProtection : PlayerStat.PhysicalProtection;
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
        PlayerStat scalingStat = attackData.AttackType == AttackType.Magic ? PlayerStat.Magic : PlayerStat.Attack;
        float statMultiplier = CalculateStat(scalingStat) / Mathf.Max(resetStats[scalingStat], 1);
        float elementMultiplier = 1 + CalculateStat(GetElementBonusStat(attackData.Element));

        float damageBonus = Mathf.Max(1 + CalculateStat(PlayerStat.DamageBonus), 0);

        int damage = Mathf.RoundToInt(attackData.Damage * statMultiplier * Mathf.Max(elementMultiplier, 0) * damageBonus);
        int staggerDamage = Mathf.RoundToInt(attackData.Stagger * CalculateStat(PlayerStat.StaggerMultiplier));
        if (hasNextAttackBonus)
        {
            damage = Mathf.RoundToInt(damage * nextAttackDamageMultiplier);
            staggerDamage = Mathf.RoundToInt(staggerDamage * nextAttackStaggerMultiplier);
        }
        return attackData.With(damage, staggerDamage)
            .WithAttacker(gameObject)
            .WithDefensePenetration(CalculateStat(PlayerStat.DefensePenetration));
    }

    static PlayerStat GetElementBonusStat(Element element) => element switch
    {
        Element.Physical => PlayerStat.PhysicalDamageBonus,
        Element.Fire => PlayerStat.FireDamageBonus,
        Element.Water => PlayerStat.WaterDamageBonus,
        Element.Wind => PlayerStat.WindDamageBonus,
        Element.Earth => PlayerStat.EarthDamageBonus,
        Element.Electric => PlayerStat.LightningDamageBonus,
        Element.Nature => PlayerStat.NatureDamageBonus,
        Element.Ice => PlayerStat.IceDamageBonus,
        _ => PlayerStat.None,
    };

    /// <summary>Pushes the Defense stat (base + armor + buffs) to Health, which applies it to incoming hits.</summary>
    void RefreshDefense()
    {
        if (health) health.SetDefense(Mathf.RoundToInt(CalculateStat(PlayerStat.Defense)));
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
        for (int i = 0; i < total.Kills; i++) EventManager.OnKill.Invoke(outgoing);
        return total;
    }


    void HandleDash()
    {
        curDashTime -= Time.deltaTime;

        if (perfectDodgeProgress >= 0 && perfectDodgeProgress <= 1)
        {
            Time.timeScale = 1 - slowCurve.Evaluate(perfectDodgeProgress) * perfectDodgeTimeScale;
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
        if (currentMana >= CalculateStat(PlayerStat.Mana)) return;
        float manaRegenRate = 1 + CalculateStat(PlayerStat.ManaRegen) / 100;
        ReplenishMana(baseResourceRegen * manaRegenRate * Time.deltaTime);
    }

    Dictionary<PlayerStat, float> GetEmptyStats()
    {
        Dictionary<PlayerStat, float> output = new ();
        for (int i = 0; i < Enum.GetNames(typeof(PlayerStat)).Length; i++)
        {
            output.Add((PlayerStat)i, 0);
        }
        return output;
    }

    public string GetStats()
    {
        string output = "Stats: ";
        for (int i = 1; i < Enum.GetNames(typeof(PlayerStat)).Length; i++)
        {
            PlayerStat stat = (PlayerStat)i;
            string statStr = "";
            // in case your wondering this foreach loop adds spaces before each capital letter so that we can convert "directly" from the enum to a string lol
            foreach (char str in stat.ToString())
            {
                if (str.ToString().ToUpper().Equals(str)) statStr += " ";
                statStr += str;
            }
            output += $"<br>{statStr}: {StatBoost.GetValueAsString(stat, CalculateStat(stat))}";
        }
        return output;
    }

    public void IncrementMana(float amount)
    {
        SetMana(currentMana + amount);
    }

    public void SetMana(float amount)
    {
        float maxMana = CalculateStat(PlayerStat.Mana);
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
        float manaRegenRate = 1 + CalculateStat(PlayerStat.ManaRegen) / 100;
        IncrementMana(perfectDodgeResourceGain * manaRegenRate);
        Time.timeScale = perfectDodgeTimeScale;
        perfectDodgeProgress = 0;
    }

    public void UpdateEquipmentStats()
    {
        ResetStats();
        Inventory inventory = Inventory.Instance;
        for (int i = 0; i < inventory.GetEquipmentCount(); i++)
        {
            Equipment equipInst = inventory.GetEquipmentAtIndex(i);

            if (equipInst == null) continue;
            ArmorSO armor = equipInst.EquipmentSO as ArmorSO;

            if (armor == null) continue;
            baseStats[PlayerStat.Defense] += armor.Defense;

            foreach (StatBoost substat in armor.Substats)
            {
                float amount = substat.Amount;
                PlayerStat stat = substat.Stat;
                BoostType boostType = Stats.IsPercentage(stat) ? BoostType.Percentage : BoostType.Flat;
                IncrementStat(stat, amount, boostType);
            }
        }
        RefreshDefense();
    }

    public void IncrementStat(PlayerStat stat, float amount, BoostType boostType)
    {
        switch (boostType)
        {
            case BoostType.Flat:
                flatStats[stat] += amount;
                break;
            case BoostType.Percentage:
                percentageStats[stat] += amount;
                break;
        }
        if (stat == PlayerStat.Defense) RefreshDefense();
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

    public void AddTemporaryBuff(PlayerStat stat, float amount, float duration, BoostType boostType)
    {
        StatBoost buff = new (stat, amount);
        StartCoroutine(BuffCoroutine(buff, boostType, duration));
    }

    /// <summary>A buff with no duration, kept until RemoveBuff ("while the armor is active"). Returns the handle to remove it.</summary>
    public StatBoost AddBuff(PlayerStat stat, float amount, BoostType boostType = BoostType.Percentage)
    {
        StatBoost buff = new (stat, amount);
        (boostType == BoostType.Percentage ? temporaryPercentBuffs : temporaryFlatBuffs).Add(buff);
        if (stat == PlayerStat.Defense) RefreshDefense();
        return buff;
    }

    public void RemoveBuff(StatBoost buff)
    {
        if (buff == null) return;
        bool removed = temporaryPercentBuffs.Remove(buff) | temporaryFlatBuffs.Remove(buff);
        if (removed && buff.Stat == PlayerStat.Defense) RefreshDefense();
    }
}

public enum BoostType { Percentage, Flat }

/// <summary>Physical hits scale with the Attack stat, Magic hits with the Magic stat.</summary>
public enum AttackType { Physical, Magic }

public struct AttackData
{
    Element element;
    AttackType attackType;
    Vector2 origin;
    DebuffData debuffData;
    int damage, stagger;
    float knockback, defensePenetration;
    bool isRanged;
    GameObject attacker;

    public AttackData(Element element, Vector2 origin, int damage, int stagger, float knockback, DebuffData debuffData = new (), GameObject attacker = null, AttackType attackType = AttackType.Physical, float defensePenetration = 0, bool isRanged = false)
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

    public Element Element { get => element; }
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
