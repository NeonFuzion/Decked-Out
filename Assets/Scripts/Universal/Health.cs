using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;

public class Health : MonoBehaviour
{
    [SerializeField] float healingMultiplier = 1;
    [SerializeField] int hp, def;
    [SerializeField] float defenseConstant = 50;
    [Tooltip("Invincibility set by skills, effects and enemy behaviour (SetInvincibility). Separate from the dash.")]
    [SerializeField] bool invincible;
    [SerializeField] GameObject prefabDmgObj, prefabHitEffect;
    [SerializeField] UnityEvent onDeath = new (), onHit = new ();
    [SerializeField] UnityEvent<float> onHealthChanged = new ();
    [Tooltip("Optional: total shield as a share of max HP, for a shield bar.")]
    [SerializeField] UnityEvent<float> onShieldChanged = new ();

    public int HP { get => hp; }
    public int MaxHP { get => maxHp; }
    /// <summary>Base defense (what SetDefense sets). Debuffs adjust it through AddDefenseModifier instead.</summary>
    public int Defense { get => def; }
    /// <summary>Defense actually applied to hits: base + debuff and buff modifiers, never below 0.</summary>
    public int EffectiveDefense => Mathf.Max(def + defenseModifier, 0);
    /// <summary>Shield points left; absorbed before HP.</summary>
    public int Shield => shields.Sum(s => s.amount);
    /// <summary>True while something blocks all healing (Warp pauses regeneration).</summary>
    public bool HealingBlocked => healingBlocks > 0;
    public float HealingMultiplier => healingMultiplier;
    public bool IsInvincible { get => invincible || dashInvincible; }
    public bool IsDashInvincible => dashInvincible;
    public UnityEvent OnDeath { get => onDeath; }
    /// <summary>True from the hit that brought HP to 0; further hits and heals are ignored.</summary>
    public bool IsDead => dead;
    /// <summary>
    /// Seconds between HP reaching 0 and onDeath, so the health bar is seen to empty first (Enemy sets this).
    /// 0 = onDeath on the killing hit.
    /// </summary>
    public float DeathDelay { get; set; }
    /// <summary>Raised on the killing hit, before DeathDelay (Enemy freezes here).</summary>
    public event System.Action Dying;
    public UnityEvent<float> OnHealthChanged => onHealthChanged;

    int maxHp, defenseModifier, healingBlocks;
    bool dashInvincible, dead;

    class ShieldLayer { public int amount; public float expiresAt; }
    readonly List<ShieldLayer> shields = new ();

    Transform healthBarCanvas;

    void Start()
    {
        maxHp = hp;
    }

    void Update()
    {
        if (shields.Count == 0) return;
        int removed = shields.RemoveAll(s => s.amount <= 0 || Time.time >= s.expiresAt);
        if (removed > 0) RaiseShieldChanged();
    }

    /// <summary>Adds a shield that absorbs damage before HP, for this many seconds (0 = until used up).</summary>
    public void AddShield(int amount, float duration = 0)
    {
        if (amount <= 0) return;
        shields.Add(new ShieldLayer { amount = amount, expiresAt = duration > 0 ? Time.time + duration : float.PositiveInfinity });
        RaiseShieldChanged();
    }

    public void ClearShields()
    {
        shields.Clear();
        RaiseShieldChanged();
    }

    /// <summary>Takes damage out of shields, oldest first. Returns what is left for HP.</summary>
    int AbsorbWithShields(int damage)
    {
        if (damage <= 0 || shields.Count == 0) return damage;
        foreach (ShieldLayer layer in shields)
        {
            int absorbed = Mathf.Min(layer.amount, damage);
            layer.amount -= absorbed;
            damage -= absorbed;
            if (damage == 0) break;
        }
        shields.RemoveAll(s => s.amount <= 0);
        RaiseShieldChanged();
        return damage;
    }

    void RaiseShieldChanged() => onShieldChanged?.Invoke(maxHp > 0 ? (float)Shield / maxHp : 0);

    /// <summary>Shifts defense without touching the base value (Weakened, defense buffs). Undo with the negative amount.</summary>
    public void AddDefenseModifier(int amount) => defenseModifier += amount;

    /// <summary>Blocks (true) or unblocks (false) all healing. Blocks stack.</summary>
    public void BlockHealing(bool block) => healingBlocks = Mathf.Max(healingBlocks + (block ? 1 : -1), 0);

    /// <summary>
    /// Applies a hit after defense: damage x defenseConstant / (defenseConstant + defense left after penetration).
    /// Returns the damage actually taken (0 while invincible). <paramref name="element"/> only colours the damage
    /// number; null is an untyped hit (white).
    /// </summary>
    public int TakeDamage(int amount, ElementSO element, Vector2 attackOrigin, float defensePenetration = 0)
    {
        if (dead) return 0;
        onHit?.Invoke();
        if (IsInvincible) return 0;
        float effectiveDefense = EffectiveDefense * (1 - Mathf.Clamp01(defensePenetration));
        int finalDamage = Mathf.RoundToInt(amount * defenseConstant / (defenseConstant + effectiveDefense));
        hp -= AbsorbWithShields(finalDamage);
        //Debug.Log($"{gameObject.name}: {amount}");
        onHealthChanged?.Invoke((float)hp / maxHp);
        if (prefabHitEffect) PrefabPool.Get(prefabHitEffect, transform.position, Quaternion.identity).GetComponent<HitEfect>().Initialize(transform.position);
        if (prefabDmgObj) SpawnDamageNumber(attackOrigin, element, finalDamage, false);

        if (amount < 0) return finalDamage;
        if (hp > 0) return finalDamage;

        dead = true;
        Dying?.Invoke();
        if (DeathDelay > 0 && isActiveAndEnabled) StartCoroutine(DieAfterDelay());
        else Die();
        return finalDamage;
    }

    IEnumerator DieAfterDelay()
    {
        yield return new WaitForSeconds(DeathDelay);
        Die();
    }

    void Die()
    {
        onDeath?.Invoke();
        if (healthBarCanvas) Destroy(healthBarCanvas.gameObject);
    }

    /// <summary>Loses HP directly, ignoring defense, shields and invincibility (a skill's own HP cost). Never kills.</summary>
    public void LoseHealth(int amount)
    {
        if (amount <= 0 || dead) return;
        hp = Mathf.Max(hp - amount, 1);
        onHealthChanged?.Invoke((float)hp / maxHp);
    }

    /// <summary>Restores HP. Returns the overflow: healing beyond max HP (used by Nourish).</summary>
    public int HealWithOverflow(int amount)
    {
        if (HealingBlocked) return 0;
        int scaled = Mathf.RoundToInt(amount * healingMultiplier);
        int overflow = Mathf.Max(hp + scaled - maxHp, 0);
        Heal(amount);
        return overflow;
    }

    public void Heal(int amount)
    {
        if (HealingBlocked || dead) return;
        hp = Mathf.Min(hp + Mathf.RoundToInt(amount * healingMultiplier), maxHp);
        onHealthChanged?.Invoke((float)hp / maxHp);
        if (prefabDmgObj) SpawnDamageNumber(Vector2.down, null, amount, true);
    }

    /// <summary>Invincibility for skills, effects and enemy behaviour. Does not touch the dash flag.</summary>
    public void SetInvincibility(bool invincible)
    {
        this.invincible = invincible;
    }

    /// <summary>Dash-only invincibility, flipped on and off by the dash animation.</summary>
    public void ToggleDashInvincibility()
    {
        dashInvincible = !dashInvincible;
    }

    /// <summary>Kept so existing animation events keep working; toggles the dash flag only.</summary>
    public void ToggleInvincibility() => ToggleDashInvincibility();

    public void Initialize(int maxHp, int def)
    {
        this.def = def;
        this.maxHp = maxHp;
        hp = maxHp;
        dead = false;
    }

    void SpawnDamageNumber(Vector2 incomingAttack, ElementSO element, int amount, bool isHeal)
    {
        Vector2 direction = incomingAttack == new Vector2() ? (Vector2)transform.position : (incomingAttack - (Vector2)transform.position);
        GameObject dmgObj = PrefabPool.Get(prefabDmgObj, transform.position, Quaternion.identity);
        dmgObj.GetComponent<DamageObject>().Instantiate((isHeal ? -1 : 1) * amount, isHeal, direction, element);
    }

    /// <summary>
    /// Changes max HP (armor with Health on it). Current HP stays as it is, clamped to the new max, so swapping
    /// armor on and off can't be used to heal.
    /// </summary>
    public void SetMaxHP(int maxHp)
    {
        maxHp = Mathf.Max(maxHp, 1);
        if (maxHp == this.maxHp) return;
        this.maxHp = maxHp;
        hp = Mathf.Min(hp, maxHp);
        onHealthChanged?.Invoke((float)hp / maxHp);
    }

    public void SetDefense(int def)
    {
        this.def = def;
    }

    public void SetHealingMultiplier(float healingMultiplier)
    {
        this.healingMultiplier = healingMultiplier;
    }
}
