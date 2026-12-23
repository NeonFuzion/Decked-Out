using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Discharge (Lightning, Magic, Melee): a burst around you, stronger for each Electrocuted enemy nearby;
/// Electrocuted enemies hit are stunned briefly and lose the effect.
/// Disruption Attack: the bonus per Electrocuted enemy and the stun's length scale with Disruption Affinity.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High).
/// Clip DischargeCast: Burst, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Discharge")]
public class DischargeSO : DisruptionAttackSO
{
    [SerializeField] GameObject burstEffect;
    [SerializeField] float radius = 3.5f, bonusPerCharged = 0.25f;
    [SerializeField] Debuff electrocuted;
    [SerializeField] DebuffData stun;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.Burst:
                SpawnVisual(skillManager, burstEffect, skillManager.Position, 0, 0.6f);
                List<Collider2D> targets = Targets.Circle(skillManager.Position, radius, skillManager.transform);
                List<DebuffManager> charged = new ();
                foreach (Collider2D target in targets)
                    if (target.TryGetComponent(out DebuffManager manager) && manager.HasDebuff(electrocuted)) charged.Add(manager);

                Hit(skillManager, targets, HitData(0).Scaled(1 + Disrupt(skillManager, bonusPerCharged * charged.Count)));
                foreach (DebuffManager chargedDebuffs in charged)
                {
                    chargedDebuffs.RemoveDebuff(electrocuted);
                    if (stun.Debuff) chargedDebuffs.InflictDebuff(stun.Debuff, Disrupt(skillManager, stun.Duration), stun.Strength);
                }
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }
}
