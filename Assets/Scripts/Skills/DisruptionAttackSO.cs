using System.Linq;
using UnityEngine;

/// <summary>
/// A Disruption Attack: a skill with a special effect that scales with the status effects on the enemy
/// (Bubble douses Burned and Electrocuted stacks, Discharge grows with Electrocuted enemies, Frostbite turns
/// defense-down into burns, Smite conducts through Dampened enemies, and so on: every class deriving from this). The status-based part of the effect is multiplied by the player's Disruption
/// Affinity (Player.DisruptionPotency); the rest of the skill is unchanged.
/// To make a new one, derive from this instead of SkillTomeSO and pass its reaction values through Disrupt.
/// </summary>
public abstract class DisruptionAttackSO : SkillTomeSO
{
    /// <summary>The caster's disruption potency: 1 at base Disruption Affinity, 1.5 at +50%.</summary>
    protected static float Potency(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        return skillManager.Player ? skillManager.Player.DisruptionPotency : 1;
    }

    /// <summary>Scales a reaction value (bonus damage, bonus multiplier, converted strength) by the caster's potency.</summary>
    protected static float Disrupt(SkillManager skillManager, float reactionValue) => reactionValue * Potency(skillManager);

    /// <summary>Integer version, for bonus damage.</summary>
    protected static int Disrupt(SkillManager skillManager, int reactionDamage) => Mathf.RoundToInt(reactionDamage * Potency(skillManager));

    /// <summary>The target's DebuffManager, or null if it can't take statuses.</summary>
    protected static DebuffManager StatusesOf(Collider2D target) =>
        target && target.TryGetComponent(out DebuffManager manager) ? manager : null;

    /// <summary>Whether the target has at least one stack of a status.</summary>
    protected static bool Has(Collider2D target, Debuff status)
    {
        DebuffManager manager = StatusesOf(target);
        return manager && status && manager.HasDebuff(status);
    }

    /// <summary>Stacks of a status on the target (0 if none).</summary>
    protected static int Stacks(Collider2D target, Debuff status)
    {
        DebuffManager manager = StatusesOf(target);
        return manager ? manager.GetStackCount(status) : 0;
    }

    /// <summary>How many different statuses the target has.</summary>
    protected static int StatusCount(Collider2D target)
    {
        DebuffManager manager = StatusesOf(target);
        return manager ? manager.ActiveDebuffs.Count() : 0;
    }

    /// <summary>
    /// A copy of a hit with a reaction damage bonus (0.5 = +50% before potency); the tome's data is unchanged.
    /// No bonus returns the hit as is.
    /// </summary>
    protected static AttackBaseData WithReaction(SkillManager skillManager, AttackBaseData hit, float bonus, bool staggerToo = false)
    {
        if (bonus <= 0) return hit;
        float multiplier = 1 + Disrupt(skillManager, bonus);
        return hit.Scaled(multiplier, staggerToo ? multiplier : 1);
    }
}
