using UnityEngine;

/// <summary>
/// Smite (Lightning, Magic, Ranged): a lightning bolt on the aimed enemy with very high stagger, Electrocuting it.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger VeryHigh, status Electrocuted).
/// Clip SmiteCast: BoltStrikes, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Smite")]
public class SmiteSO : SkillTomeSO
{
    [SerializeField] GameObject boltEffect;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BoltStrikes:
                Collider2D target = AimTarget(sm);
                if (!target) break;
                SpawnVisual(sm, boltEffect, target.transform.position, 0, 0.5f);
                Hit(sm, target, HitData(0));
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
