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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.SporesReleased:
                Collider2D target = AimTarget(skillManager);
                Vector2 direction = target ? ((Vector2)target.transform.position - skillManager.Position) : skillManager.AimDirection;
                SkillObject sporeCloud = Fire(skillManager, spores, direction, speed, range, radius: radius);
                sporeCloud.Kind = "spores";
                sporeCloud.Target = target;
                sporeCloud.Homing = homing;
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject sporeCloud, Collider2D enemy)
    {
        if (enemy.TryGetComponent(out Enemy enemyComponent) && enemyComponent.IsBoss)
        {
            Apply(enemy, bossBlind);
            Apply(enemy, bossDamageDown);
        }
        else Apply(enemy, infected);
    }
}
