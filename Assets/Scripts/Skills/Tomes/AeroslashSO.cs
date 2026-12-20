using UnityEngine;

/// <summary>
/// Aeroslash (Wind, Physical, Melee): a quick slash with a blade of wind, knocking enemies back and slowing them.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Med, knockback Med, debuff Slowed).
/// Clip AeroslashCast: BladeConnects, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Aeroslash")]
public class AeroslashSO : SkillTomeSO
{
    [SerializeField] float range = 2f, coneAngle = 90f;
    [Tooltip("Optional visual spawned at the player, rotated toward the aim.")]
    [SerializeField] GameObject slashEffect;
    [Tooltip("Upgrade A: also blind enemies in an area around you.")]
    [SerializeField] bool upgradeA;
    [SerializeField] float blindRadius = 3f;
    [SerializeField] DebuffData blind;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BladeConnects:
                SpawnVisual(sm, slashEffect, sm.Position, AimAngle(sm), 0.5f);
                Hit(sm, Targets.Cone(sm.Position, sm.AimDirection, range, coneAngle, sm.transform), HitData(0));
                if (upgradeA) Apply(Targets.Circle(sm.Position, blindRadius, sm.transform), blind);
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
