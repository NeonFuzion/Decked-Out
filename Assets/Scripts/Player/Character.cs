using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A playable character (Knight, ...): one prefab each, holding the character's base stats, look and weapon.
/// The weapon is part of the character (there are no weapon items): each subclass decides how its light attack
/// is animated and how it hits. WeaponParent drives the timing (input, combo index, animation events) and calls in here.
/// The character is chosen before a run starts, so it never changes mid-game.
/// </summary>
public abstract class Character : MonoBehaviour
{
    [SerializeField] string characterName = "Knight";
    [SerializeField] [TextArea(1, 5)] string description;
    [Tooltip("Base stats before equipment. Stats not listed use the defaults in Character.DefaultStats.")]
    [SerializeField] List<StatValue> baseStats = new ();
    [Tooltip("How strong this character's dash is (1 = normal). Scales Vanish's damage and cooldown.")]
    [SerializeField] float dashStrength = 1;
    [SerializeField] SpriteRenderer spriteRenderer;

    [Header("Weapon")]
    [SerializeField] Sprite weaponSprite;
    [Tooltip("Speed of the attack animations (1 = as authored).")]
    [SerializeField] float attackSpeed = 1;
    [SerializeField] float knockback;
    [SerializeField] Element element;
    [Tooltip("Mouse: the weapon points at the cursor. Static: it only flips left/right.")]
    [SerializeField] WeaponHoldStyle weaponHoldStyle = WeaponHoldStyle.Mouse;
    [Tooltip("The light-attack combo, in order. Each step's animation name, damage and stagger.")]
    [SerializeField] AttackSequenceData[] attackCombo;

    Player player;

    public string CharacterName => characterName;
    public string Description => description;
    public float DashStrength => dashStrength;
    public SpriteRenderer SpriteRenderer => spriteRenderer ? spriteRenderer : GetComponentInChildren<SpriteRenderer>();

    public Sprite WeaponSprite => weaponSprite;
    public float AttackSpeed => attackSpeed;
    public float Knockback => knockback;
    public Element Element => element;
    public WeaponHoldStyle WeaponHoldStyle => weaponHoldStyle;
    public AttackSequenceData[] AttackCombo => attackCombo;
    protected Player Player => player ? player : player = GetComponentInParent<Player>();

    public int ComboLength => attackCombo == null ? 0 : attackCombo.Length;
    public int NextComboIndex(int index) => ComboLength > 1 ? (index + 1) % ComboLength : 0;
    public AttackSequenceData ComboStep(int index) => attackCombo[Mathf.Clamp(index, 0, ComboLength - 1)];

    /// <summary>Called once when the weapon is set up: place and size the weapon's parts for this character.</summary>
    public virtual void SetUpWeapon(WeaponParent weapon) { }

    /// <summary>Starts the animation for combo step <paramref name="index"/>.</summary>
    public abstract void PlayAttack(WeaponParent weapon, int index);

    /// <summary>The attack animation's DealDamage event: hit whatever combo step <paramref name="index"/> reaches.</summary>
    public abstract void AttackHit(WeaponParent weapon, int index, Vector2 mousePosition);

    /// <summary>This character's base stats: the defaults, overridden by the list on the prefab.</summary>
    public Dictionary<PlayerStat, float> BuildStats()
    {
        Dictionary<PlayerStat, float> stats = DefaultStats();
        foreach (StatValue entry in baseStats)
            if (entry.stat != PlayerStat.None) stats[entry.stat] = entry.value;
        return stats;
    }

    /// <summary>
    /// The base stats every character starts from (these were the Player's built-in stats before characters existed).
    /// </summary>
    public static Dictionary<PlayerStat, float> DefaultStats() => new ()
    {
        { PlayerStat.Attack, 10 },
        { PlayerStat.Magic, 10 },
        { PlayerStat.Defense, 1 },
        { PlayerStat.Health, 100 },
        { PlayerStat.Mana, 100 },
        { PlayerStat.ManaRegen, 5 },
        { PlayerStat.ReactionAffinity, 10 },
        { PlayerStat.StaggerMultiplier, 1 },
        { PlayerStat.DefensePenetration, 0 },
        { PlayerStat.PhysicalDamageBonus, 0 },
        { PlayerStat.FireDamageBonus, 0 },
        { PlayerStat.WaterDamageBonus, 0 },
        { PlayerStat.WindDamageBonus, 0 },
        { PlayerStat.EarthDamageBonus, 0 },
        { PlayerStat.LightningDamageBonus, 0 },
        { PlayerStat.NatureDamageBonus, 0 },
        { PlayerStat.IceDamageBonus, 0 },
        { PlayerStat.MoveSpeed, 0 },
        { PlayerStat.AttackSpeed, 0 },
        { PlayerStat.DamageBonus, 0 },
        { PlayerStat.PhysicalProtection, 0 },
        { PlayerStat.MagicProtection, 0 },
        { PlayerStat.TurnTime, 0 }
    };

    /// <summary>Fills the stat list with every default stat, for a new character prefab.</summary>
    public void ResetStatsToDefaults()
    {
        baseStats.Clear();
        foreach (KeyValuePair<PlayerStat, float> pair in DefaultStats()) baseStats.Add(new StatValue(pair.Key, pair.Value));
    }
}

public enum WeaponHoldStyle { Static, Mouse }

[Serializable]
public struct StatValue
{
    public PlayerStat stat;
    public float value;

    public StatValue(PlayerStat stat, float value)
    {
        this.stat = stat;
        this.value = value;
    }
}

/// <summary>One step of a light-attack combo.</summary>
[Serializable]
public class AttackSequenceData
{
    [SerializeField] string animation;
    [SerializeField] int damage, stagger;

    public string Animation { get => animation; }
    public int Damage { get => damage; }
    public int Stagger { get => stagger; }
}
