using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class Stats
{
    public static bool IsPercentage(PlayerStat stat)
    {
        return stat >= PlayerStat.StaggerMultiplier;
    }
}

public enum PlayerStat
{
    None,
    Attack, Magic, Defense, Health,
    Mana, ManaRegen,
    ReactionAffinity, StaggerMultiplier, DefensePenetration,
    PhysicalDamageBonus, FireDamageBonus, WaterDamageBonus,
    WindDamageBonus, EarthDamageBonus, LightningDamageBonus,
    NatureDamageBonus, IceDamageBonus,
    // Added for skills. Keep new stats at the end: assets store stats as numbers.
    // All of these are percentages: 0.2 = +20%.
    MoveSpeed, AttackSpeed, DamageBonus, PhysicalProtection, MagicProtection, TurnTime
}

[System.Serializable]
public class StatBoost
{
    [SerializeField] PlayerStat stat;
    [SerializeField] float amount;

    public StatBoost(PlayerStat stat, float amount)
    {
        this.stat = stat;
        this.amount = amount;
    }

    public void ChangeAmount(float amount) => this.amount += amount;
    public void SetAmount(float amount) => this.amount = amount;
    
    public PlayerStat Stat { get => stat; }
    public float Amount { get => amount; }
    public static string GetValueAsString(PlayerStat stat, float amount)
    {
        return Stats.IsPercentage(stat) ? amount * 100 + "%" : amount + "";
    }
    public override string ToString()
    {
        string amountStr = GetValueAsString(stat, amount);
        return $"{stat} +{amountStr}";
    }
}