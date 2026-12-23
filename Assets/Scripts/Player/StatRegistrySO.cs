using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every stat, in display order, plus a named slot for each stat that code asks for by identity (the Player's
/// derived values, skill buffs, equipment effects). Code reaches it through a [SerializeField] reference
/// (Player.Stats); it is never looked up at runtime. The list order matches the old PlayerStat enum (minus None),
/// which EnumMigration relies on.
/// </summary>
[CreateAssetMenu(menuName = "Enums/Stat Registry")]
public class StatRegistrySO : ScriptableObject
{
    [Tooltip("Every stat, in display order. New stats go at the end.")]
    [SerializeField] StatSO[] stats;

    [Header("Stats code refers to")]
    [SerializeField] StatSO attack;
    [SerializeField] StatSO magic, defense, health, mana, manaRegen;
    [SerializeField] StatSO disruptionAffinity, staggerMultiplier, defensePenetration;
    [SerializeField] StatSO moveSpeed, attackSpeed, damageBonus;
    [SerializeField] StatSO physicalProtection, magicProtection, summonDamageBonus;

    public IReadOnlyList<StatSO> All => stats;

    public StatSO Attack => attack;
    public StatSO Magic => magic;
    public StatSO Defense => defense;
    public StatSO Health => health;
    public StatSO Mana => mana;
    public StatSO ManaRegen => manaRegen;
    public StatSO DisruptionAffinity => disruptionAffinity;
    public StatSO StaggerMultiplier => staggerMultiplier;
    public StatSO DefensePenetration => defensePenetration;
    public StatSO MoveSpeed => moveSpeed;
    public StatSO AttackSpeed => attackSpeed;
    public StatSO DamageBonus => damageBonus;
    public StatSO PhysicalProtection => physicalProtection;
    public StatSO MagicProtection => magicProtection;
    public StatSO SummonDamageBonus => summonDamageBonus;

    /// <summary>A table with every stat at its default value: a character's starting point (Character.BuildStats).</summary>
    public Dictionary<StatSO, float> DefaultValues()
    {
        Dictionary<StatSO, float> values = new ();
        foreach (StatSO stat in stats)
            if (stat) values[stat] = stat.DefaultValue;
        return values;
    }

    /// <summary>A table with every stat at 0 (the Player's buff and bonus tables).</summary>
    public Dictionary<StatSO, float> ZeroValues()
    {
        Dictionary<StatSO, float> values = new ();
        foreach (StatSO stat in stats)
            if (stat) values[stat] = 0;
        return values;
    }
}
