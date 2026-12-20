using UnityEngine;

/// <summary>
/// Infect (Nature, Physical, Ranged/Support): spores home in on the aimed enemy. If they land, it becomes Infected and
/// fights for you. Bosses are Blinded and deal less damage instead.
/// Clip InfectCast: SporesReleased, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Infect")]
public class InfectSO : SkillTomeSO
{
    [SerializeField] GameObject spores;
    [SerializeField] float speed = 6f, range = 12f, homing = 240f, radius = 0.6f;
    [SerializeField] DebuffData infected, bossBlind, bossDamageDown;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.SporesReleased:
                Collider2D target = AimTarget(sm);
                Vector2 dir = target ? ((Vector2)target.transform.position - sm.Position) : sm.AimDirection;
                SkillObject s = Fire(sm, spores, dir, speed, range, radius: radius);
                s.Kind = "spores";
                s.Target = target;
                s.Homing = homing;
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject s, Collider2D enemy)
    {
        if (enemy.TryGetComponent(out Enemy e) && e.IsBoss)
        {
            Apply(enemy, bossBlind);
            Apply(enemy, bossDamageDown);
        }
        else Apply(enemy, infected);
    }
}
