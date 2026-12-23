using UnityEngine;

/// <summary>
/// Shackle (Haunted, Magic, Ranged): spectral chains wrap the enemy with the most HP, draining it quickly as lifesteal
/// and Soul. It is Slowed and Disarmed while chained.
/// Damage Stagger Pairs: [0] tick (damage Med, stagger High). Slowed and Disarmed are the debuffs below.
/// Clip ShackleCast: ChainsWrap, Recovery. Chains: DrainTick every tickInterval (or from their own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Shackle")]
public class ShackleSO : SkillTomeSO
{
    [SerializeField] GameObject spectralChains;
    [SerializeField] float range = 9f, duration = 4f, tickInterval = 0.3f, lifesteal = 0.3f, soulPerDamage = 0.2f;
    [SerializeField] DebuffData slowed, disarmed;
    [SerializeField] bool timerTicks = true;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.ChainsWrap:
                Collider2D target = Targets.HighestHP(skillManager.Position, range, skillManager.transform);
                if (!target) break;
                SkillObject chains = SpawnObject(skillManager, spectralChains, target.transform.position, 0, duration);
                chains.Kind = "chains";
                chains.Target = target;
                chains.Attached = target.transform;
                Apply(target, new DebuffData(duration, slowed.Strength, slowed.Debuff));
                Apply(target, new DebuffData(duration, disarmed.Strength, disarmed.Debuff));
                if (timerTicks) chains.Repeat(SkillEvents.DrainTick, tickInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject chains, string eventName)
    {
        if (eventName != SkillEvents.DrainTick) { base.HandleObjectEvent(chains, eventName); return; }
        SkillManager skillManager = chains.Caster;
        if (!skillManager || !chains.Target) { chains.Release(); return; }

        HitResult result = Hit(chains, chains.Target, HitData(0));
        Lifesteal(skillManager, lifesteal);
        skillManager.Player.IncrementResource(CombatResource.Soul, result.DamageDealt * soulPerDamage);
    }
}
