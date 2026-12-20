using UnityEngine;

/// <summary>
/// Catapult (Earth, Physical, Ranged): raise a large boulder and throw it.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Med), [1] upgrade A shatter (damage Med, area).
/// Clip CatapultCast: BoulderRises, Throw, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Catapult")]
public class CatapultSO : SkillTomeSO
{
    [SerializeField] GameObject boulderVisual, boulderProjectile;
    [SerializeField] float speed = 11f, range = 9f, radius = 0.8f;
    [Tooltip("Upgrade A: the boulder shatters on impact, hitting an area (Damage Stagger Pairs[1]).")]
    [SerializeField] bool upgradeA;
    [SerializeField] float shatterRadius = 2.5f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BoulderRises:
                SpawnVisual(sm, boulderVisual, sm.Position + Vector2.up, 0, 0.6f);
                break;
            case SkillEvents.Throw:
                Fire(sm, boulderProjectile, sm.AimDirection, speed, range, radius: radius);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject boulder, Collider2D enemy) => Hit(boulder, enemy, HitData(0));

    public override void OnObjectImpact(SkillObject boulder, Vector2 position)
    {
        if (!upgradeA || !boulder.Caster) return;
        Hit(boulder.Caster, Targets.Circle(position, shatterRadius, boulder.Caster.transform), HitData(1), position);
    }
}
