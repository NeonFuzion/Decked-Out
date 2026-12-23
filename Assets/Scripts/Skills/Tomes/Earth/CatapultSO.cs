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
    [Tooltip("Plays where the boulder stops (hits an enemy, a wall, or the end of its range): it breaks apart.")]
    [SerializeField] GameObject breakEffect;
    [SerializeField] float speed = 16f, range = 9f, radius = 0.8f;
    [Tooltip("Upgrade A: the boulder shatters on impact, hitting an area (Damage Stagger Pairs[1]).")]
    [SerializeField] bool upgradeA;
    [SerializeField] float shatterRadius = 2.5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.BoulderRises:
                SpawnVisual(skillManager, boulderVisual, skillManager.Position + Vector2.up, 0, 0.6f);
                break;
            case SkillEvents.Throw:
                Fire(skillManager, boulderProjectile, skillManager.AimDirection, speed, range, radius: radius);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject boulder, Collider2D enemy) => Hit(boulder, enemy, HitData(0));

    public override void OnObjectImpact(SkillObject boulder, Vector2 position)
    {
        if (boulder is null) throw new System.ArgumentNullException(nameof(boulder));
        if (!boulder.Caster) return;
        SpawnVisual(boulder.Caster, breakEffect, position, 0, 1.2f);
        if (!upgradeA) return;
        Hit(boulder.Caster, Targets.Circle(position, shatterRadius, boulder.Caster.transform), HitData(1), position);
    }
}
