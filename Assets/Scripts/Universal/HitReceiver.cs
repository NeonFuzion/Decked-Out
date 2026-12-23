using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A component that can change or cancel hits its object takes, before damage is applied:
/// protection stats, Vulnerable, Flying dodging melee, Parry negating a hit.
/// HitReceiver asks every IHitModifier on the same object, in component order.
/// </summary>
public interface IHitModifier
{
    /// <summary>Change the hit in place. Return false to ignore it completely (no damage, no effects).</summary>
    bool ModifyIncoming(ref AttackData data);
}

/// <summary>
/// One entry point for every hit a Being takes. Caches the target's components and applies
/// damage, stagger, knockback and debuff in one place, so every attacker (player weapons,
/// skills, enemies, damage over time) goes through the same path.
/// Added automatically the first time something is hit, so existing prefabs need no changes.
/// </summary>
public class HitReceiver : MonoBehaviour
{
    Health health;
    Stagger stagger;
    Movement movement;
    DebuffManager debuffManager;
    Enemy enemy;
    readonly List<IHitModifier> modifiers = new ();

    /// <summary>Raised after a hit is applied (not while invincible), with what it did. The "on damage taken" hook.</summary>
    public event Action<AttackData, HitResult> Received;

    /// <summary>Raised after every hit this object takes (even while invincible).</summary>
    public event Action<AttackData> Hit;

    /// <summary>Raised once, on the hit that brings HP from above 0 to 0 or below.</summary>
    public event Action<AttackData> Killed;

    public Health Health => health;

    void Awake()
    {
        health = GetComponent<Health>();
        stagger = GetComponent<Stagger>();
        movement = GetComponent<Movement>();
        debuffManager = GetComponent<DebuffManager>();
        enemy = GetComponent<Enemy>();
    }

    /// <summary>
    /// Gets the HitReceiver on this object, adding one if the prefab doesn't have it yet.
    /// Returns null for things that can't be hit (walls, items, triggers), so nothing is added to them.
    /// </summary>
    public static HitReceiver Of(Component target)
    {
        if (!target) return null;
        if (target.TryGetComponent(out HitReceiver receiver)) return receiver;

        bool hittable = target.TryGetComponent(out Health _) || target.TryGetComponent(out Stagger _)
            || target.TryGetComponent(out Movement _) || target.TryGetComponent(out DebuffManager _);
        return hittable ? target.gameObject.AddComponent<HitReceiver>() : null;
    }

    /// <summary>
    /// Applies a hit that the attacker has already scaled by its own stats.
    /// Returns true if this hit killed the target.
    /// </summary>
    public bool ReceiveHit(AttackData data) => ReceiveHitDetailed(data).Killed;

    /// <summary>Applies a hit and reports whether it landed, the damage taken after defense, and whether it killed.</summary>
    public HitResult ReceiveHitDetailed(AttackData data)
    {
        bool killed = false;
        int damageDealt = 0;

        // Components can be added after Awake (Player adds DebuffManager at runtime), so look them up per hit.
        if (!debuffManager) TryGetComponent(out debuffManager);
        GetComponents(modifiers);
        foreach (IHitModifier modifier in modifiers)
            if (!modifier.ModifyIncoming(ref data)) return default;

        // A staggered or stunned enemy takes extra damage from the player, scaled by their Stagger Multiplier.
        if (enemy && enemy.IsStaggered && !(health && health.IsDead))
        {
            float multiplier = Player.StaggerMultiplierOf(data.Attacker);
            if (!Mathf.Approximately(multiplier, 1)) data = data.WithDamage(Mathf.RoundToInt(data.Damage * multiplier));
        }

        if (health)
        {
            if (health.IsDead) return default;   // dying: its bar is draining, ignore further hits
            bool wasAlive = health.HP > 0;
            // TakeDamage still raises onHit while invincible (the player's perfect dodge relies on it).
            damageDealt = health.TakeDamage(data.Damage, data.Element, data.Origin, data.DefensePenetration);

            if (health.IsInvincible)
            {
                Hit?.Invoke(data);
                return default;
            }

            killed = wasAlive && health.HP <= 0;
        }

        if (stagger) stagger.TakeStagger(data.Stagger, data.Origin, data.Attacker);
        if (movement) movement.ApplyKnockback(data.Origin, data.Knockback);

        DebuffData debuff = data.DebuffData;
        if (debuffManager && debuff.Debuff)
            debuffManager.InflictDebuff(debuff.Debuff, debuff.Duration, debuff.Strength, Player.PotencyOf(data.Attacker));

        HitResult result = new (1, damageDealt, killed ? 1 : 0);
        Hit?.Invoke(data);
        Received?.Invoke(data, result);
        if (killed) Killed?.Invoke(data);
        return result;
    }
}

/// <summary>What a hit (or a group of hits) did: how many targets it landed on, damage dealt after defense, kills.</summary>
public readonly struct HitResult
{
    public readonly int Landed, DamageDealt, Kills;

    public HitResult(int landed, int damageDealt, int kills)
    {
        Landed = landed;
        DamageDealt = damageDealt;
        Kills = kills;
    }

    public bool Any => Landed > 0;
    public bool Killed => Kills > 0;
    public HitResult Add(HitResult other) => new (Landed + other.Landed, DamageDealt + other.DamageDealt, Kills + other.Kills);
}
