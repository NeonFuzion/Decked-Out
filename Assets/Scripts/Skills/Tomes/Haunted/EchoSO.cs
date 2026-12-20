using UnityEngine;

/// <summary>
/// Echo (Haunted, Magic, Ranged): a small fast sphere that pierces enemies and bounces off walls up to 3 times,
/// turning toward a new target after each bounce.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Low).
/// Clip EchoCast: SphereReleased, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Echo")]
public class EchoSO : SkillTomeSO
{
    [SerializeField] GameObject sphere;
    [SerializeField] float speed = 16f, range = 25f, radius = 0.4f, retargetRange = 10f;
    [SerializeField] int bounces = 3;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.SphereReleased:
                Fire(sm, sphere, sm.AimDirection, speed, range, pierce: -1, bounces: bounces, radius: radius);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject s, Collider2D enemy) => Hit(s, enemy, HitData(0));

    /// <summary>After each bounce, redirect toward the nearest target in front of the new direction.</summary>
    public override void HandleObjectEvent(SkillObject s, string eventName)
    {
        if (s is null) throw new System.ArgumentNullException(nameof(s));
        if (eventName != SkillEvents.Bounce) { base.HandleObjectEvent(s, eventName); return; }
        foreach (Collider2D c in Targets.Nearest(s.Position, 5, retargetRange, s.Caster ? s.Caster.transform : null))
        {
            Vector2 to = (Vector2)c.transform.position - s.Position;
            if (Vector2.Dot(to, s.Direction) <= 0) continue;
            s.Direction = to.normalized;
            break;
        }
    }
}
