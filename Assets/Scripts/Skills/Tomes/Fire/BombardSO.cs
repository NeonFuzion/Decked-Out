using UnityEngine;

/// <summary>
/// Bombard (Fire, Magic, Ranged): meteors strike a large area around the enemy with the most HP, burning it.
/// Disruption Attack: meteors hit Burned enemies harder (so the first meteor sets up the rest).
/// Damage Stagger Pairs: [0] impact (damage Med, stagger Med, status Burned).
/// Clip BombardCast: MeteorCalled (one keyframe per meteor, e.g. 3), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Bombard")]
public class BombardSO : DisruptionAttackSO
{
    [SerializeField] GameObject meteor;
    [SerializeField] Debuff burned;
    [Tooltip("Bonus damage against Burned enemies (0.4 = +40%), scaled by Disruption Affinity.")]
    [SerializeField] float stokeBonus = 0.4f;
    [SerializeField] float targetRange = 12f, impactRadius = 3f, fallTime = 0.6f, scatter = 1.5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.MeteorCalled:
                Collider2D target = Targets.HighestHP(skillManager.Position, targetRange, skillManager.transform);
                Vector2 position = (target ? (Vector2)target.transform.position : skillManager.AimPoint) + Random.insideUnitCircle * scatter;
                SkillObject meteorObject = SpawnObject(skillManager, meteor, position, 0, fallTime);
                meteorObject.Kind = "meteor";
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    /// <summary>The meteor lands when its fall time runs out.</summary>
    public override void OnObjectExpired(SkillObject meteorObject)
    {
        if (meteorObject is null) throw new System.ArgumentNullException(nameof(meteorObject));
        if (meteorObject.Caster)
            foreach (Collider2D target in Targets.Circle(meteorObject.Position, impactRadius, meteorObject.Caster.transform))
                Hit(meteorObject, target, WithReaction(meteorObject.Caster, HitData(0), Has(target, burned) ? stokeBonus : 0));
        meteorObject.Release();
    }
}
