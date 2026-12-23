using UnityEngine;

/// <summary>
/// Smite (Lightning, Magic, Ranged): a lightning bolt on the aimed enemy with very high stagger, Electrocuting it.
/// Disruption Attack: water conducts. A Dampened target takes bonus damage, and the bolt arcs to every other
/// Dampened enemy nearby.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger VeryHigh, status Electrocuted).
/// Clip SmiteCast: BoltStrikes, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Smite")]
public class SmiteSO : DisruptionAttackSO
{
    [SerializeField] GameObject boltEffect;
    [SerializeField] Debuff dampened;
    [Tooltip("Bonus damage against Dampened enemies (0.6 = +60%), scaled by Disruption Affinity.")]
    [SerializeField] float conductBonus = 0.6f;
    [SerializeField] float arcRange = 5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.BoltStrikes:
                Collider2D target = AimTarget(skillManager);
                if (!target) break;
                SpawnVisual(skillManager, boltEffect, target.transform.position, 0, 0.5f);
                bool conducts = Has(target, dampened);
                Hit(skillManager, target, WithReaction(skillManager, HitData(0), conducts ? conductBonus : 0));
                if (!conducts) break;
                // Arc through the water to every other Dampened enemy in range.
                foreach (Collider2D other in Targets.Circle(target.transform.position, arcRange, skillManager.transform))
                {
                    if (other == target || !Has(other, dampened)) continue;
                    SpawnVisual(skillManager, boltEffect, other.transform.position, 0, 0.5f);
                    Hit(skillManager, other, WithReaction(skillManager, HitData(0), conductBonus));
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
