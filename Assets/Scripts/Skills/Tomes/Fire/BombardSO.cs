using UnityEngine;

/// <summary>
/// Bombard (Fire, Magic, Ranged): meteors strike a large area around the enemy with the most HP, burning it.
/// Damage Stagger Pairs: [0] impact (damage Med, stagger Med, status Burned).
/// Clip BombardCast: MeteorCalled (one keyframe per meteor, e.g. 3), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Bombard")]
public class BombardSO : SkillTomeSO
{
    [SerializeField] GameObject meteor;
    [SerializeField] float targetRange = 12f, impactRadius = 3f, fallTime = 0.6f, scatter = 1.5f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.MeteorCalled:
                Collider2D target = Targets.HighestHP(sm.Position, targetRange, sm.transform);
                Vector2 pos = (target ? (Vector2)target.transform.position : sm.AimPoint) + Random.insideUnitCircle * scatter;
                SkillObject m = SpawnObject(sm, meteor, pos, 0, fallTime);
                m.Kind = "meteor";
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    /// <summary>The meteor lands when its fall time runs out.</summary>
    public override void OnObjectExpired(SkillObject m)
    {
        if (m is null) throw new System.ArgumentNullException(nameof(m));
        Hit(m, Targets.Circle(m.Position, impactRadius, m.Caster ? m.Caster.transform : null), HitData(0));
        m.Release();
    }
}
