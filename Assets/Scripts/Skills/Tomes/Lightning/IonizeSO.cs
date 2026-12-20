using UnityEngine;

/// <summary>
/// Ionize (Lightning, Magic, Ranged): a beam that chains between enemies, with bonus damage to enemies charging an attack.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High).
/// Clip IonizeCast: BeamFires, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Ionize")]
public class IonizeSO : SkillTomeSO
{
    [SerializeField] GameObject beamEffect;
    [SerializeField] int jumps = 3;
    [SerializeField] float jumpRange = 4f, chargingBonus = 1.75f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BeamFires:
                Collider2D first = AimTarget(sm);
                if (!first) break;
                foreach (Collider2D enemy in Targets.Chain(first, jumps, jumpRange, sm.transform))
                {
                    SpawnVisual(sm, beamEffect, enemy.transform.position, 0, 0.4f);
                    bool charging = enemy.TryGetComponent(out Enemy e) && e.IsChargingAttack;
                    Hit(sm, enemy, charging ? HitData(0).Scaled(chargingBonus) : HitData(0));
                }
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
