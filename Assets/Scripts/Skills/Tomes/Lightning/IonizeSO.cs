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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.BeamFires:
                Collider2D first = AimTarget(skillManager);
                if (!first) break;
                foreach (Collider2D enemy in Targets.Chain(first, jumps, jumpRange, skillManager.transform))
                {
                    SpawnVisual(skillManager, beamEffect, enemy.transform.position, 0, 0.4f);
                    bool charging = enemy.TryGetComponent(out Enemy enemyComponent) && enemyComponent.IsChargingAttack;
                    Hit(skillManager, enemy, charging ? HitData(0).Scaled(chargingBonus) : HitData(0));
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
