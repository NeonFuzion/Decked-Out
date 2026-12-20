using UnityEngine;

/// <summary>
/// Fireworks (Fire, Magic, Ranged): many small explosions around the aimed point, with knockback and stagger.
/// Damage Stagger Pairs: [0] each explosion (damage Low, stagger High, knockback Med).
/// Clip FireworksCast: Explosion (one keyframe per explosion, e.g. 5), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Fireworks")]
public class FireworksSO : SkillTomeSO
{
    [SerializeField] GameObject explosionEffect;
    [SerializeField] float areaRadius = 3f, explosionRadius = 1.2f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Explosion:
                Vector2 pos = sm.AimPoint + Random.insideUnitCircle * areaRadius;
                SpawnVisual(sm, explosionEffect, pos, 0, 0.6f);
                Hit(sm, Targets.Circle(pos, explosionRadius, sm.transform), HitData(0), pos);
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
