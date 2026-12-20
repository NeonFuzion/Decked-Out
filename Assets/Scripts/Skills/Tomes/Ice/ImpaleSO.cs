using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Impale (Ice, Physical, Melee): impale a nearby target with a large ice crystal, slowing it and dealing high stagger.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High, debuff Slowed), [1] upgrade B kick (extra damage, knockback High).
/// Clip ImpaleCast: CrystalForms, CrystalPierces, (upgrade B: Kick), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Impale")]
public class ImpaleSO : SkillTomeSO
{
    [SerializeField] float range = 4f, ringRadius = 3f, crystalLifetime = 1f;
    [SerializeField] GameObject iceCrystal;
    [Tooltip("Upgrade A: impale every target in a ring around you.")]
    [SerializeField] bool upgradeA;
    [Tooltip("Upgrade B: kick the target away after the hit (uses Damage Stagger Pairs[1]).")]
    [SerializeField] bool upgradeB;

    const string TargetsKey = "targets";

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.CrystalForms:
                List<Collider2D> targets = upgradeA
                    ? Targets.Ring(sm.Position, ringRadius * 0.5f, ringRadius * 1.2f, sm.transform)
                    : Targets.Nearest(sm.Position, 1, range, sm.transform);
                sm.Set(TargetsKey, targets);
                foreach (Collider2D t in targets) SpawnVisual(sm, iceCrystal, t.transform.position, 0, crystalLifetime);
                break;

            case SkillEvents.CrystalPierces:
                Hit(sm, sm.Get<List<Collider2D>>(TargetsKey), HitData(0));
                break;

            case SkillEvents.Kick:
                if (upgradeB) Hit(sm, sm.Get<List<Collider2D>>(TargetsKey), HitData(1));
                break;

            case SkillEvents.Recovery:
                sm.EndSkill();
                break;

            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }
}
