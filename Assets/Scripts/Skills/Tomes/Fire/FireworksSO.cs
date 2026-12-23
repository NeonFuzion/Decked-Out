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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.Explosion:
                Vector2 position = skillManager.AimPoint + Random.insideUnitCircle * areaRadius;
                SpawnVisual(skillManager, explosionEffect, position, 0, 0.6f);
                Hit(skillManager, Targets.Circle(position, explosionRadius, skillManager.transform), HitData(0), position);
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
