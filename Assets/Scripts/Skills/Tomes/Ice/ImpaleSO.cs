using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Impale (Ice, Physical, Melee): impale a nearby target with a large ice crystal, slowing it and dealing high stagger.
/// Disruption Attack: Dampened targets freeze solid: they lose Dampened and are Immobilized (longer with Disruption Affinity).
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High, debuff Slowed), [1] upgrade B kick (extra damage, knockback High).
/// Clip ImpaleCast: CrystalForms, CrystalPierces, (upgrade B: Kick), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Impale")]
public class ImpaleSO : DisruptionAttackSO
{
    [SerializeField] Debuff dampened, immobilized;
    [Tooltip("Seconds a Dampened target stays frozen (Immobilized), scaled by Disruption Affinity.")]
    [SerializeField] float freezeDuration = 1.5f;
    [SerializeField] float range = 4f, ringRadius = 3f, crystalLifetime = 1f;
    [SerializeField] GameObject iceCrystal;
    [Tooltip("Upgrade A: impale every target in a ring around you.")]
    [SerializeField] bool upgradeA;
    [Tooltip("Upgrade B: kick the target away after the hit (uses Damage Stagger Pairs[1]).")]
    [SerializeField] bool upgradeB;

    const string TargetsKey = "targets";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.CrystalForms:
                List<Collider2D> targets = upgradeA
                    ? Targets.Ring(skillManager.Position, ringRadius * 0.5f, ringRadius * 1.2f, skillManager.transform)
                    : Targets.Nearest(skillManager.Position, 1, range, skillManager.transform);
                skillManager.Set(TargetsKey, targets);
                foreach (Collider2D target in targets) SpawnVisual(skillManager, iceCrystal, target.transform.position, 0, crystalLifetime);
                break;

            case SkillEvents.CrystalPierces:
                List<Collider2D> pierced = skillManager.Get<List<Collider2D>>(TargetsKey);
                Hit(skillManager, pierced, HitData(0));
                if (pierced != null && immobilized)
                    foreach (Collider2D target in pierced)
                    {
                        if (!Has(target, dampened)) continue;
                        DebuffManager statuses = StatusesOf(target);
                        statuses.RemoveDebuff(dampened);
                        statuses.InflictDebuff(immobilized, Disrupt(skillManager, freezeDuration), 0);
                    }
                break;

            case SkillEvents.Kick:
                if (upgradeB) Hit(skillManager, skillManager.Get<List<Collider2D>>(TargetsKey), HitData(1));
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
