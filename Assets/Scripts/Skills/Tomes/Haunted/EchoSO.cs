using UnityEngine;

/// <summary>
/// Echo (Haunted, Magic, Ranged): a small fast sphere that pierces enemies and bounces off walls up to 3 times,
/// turning toward a new target after each bounce.
/// Disruption Attack: resonates with afflictions. Bonus damage for each different status on the enemy hit.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Low).
/// Clip EchoCast: SphereReleased, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Echo")]
public class EchoSO : DisruptionAttackSO
{
    [Tooltip("Bonus damage per different status on the enemy (0.15 = +15% each), scaled by Disruption Affinity.")]
    [SerializeField] float bonusPerStatus = 0.15f;
    [SerializeField] GameObject sphere;
    [SerializeField] float speed = 16f, range = 25f, radius = 0.4f, retargetRange = 10f;
    [SerializeField] int bounces = 3;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.SphereReleased:
                Fire(skillManager, sphere, skillManager.AimDirection, speed, range, pierce: -1, bounces: bounces, radius: radius);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject echoObject, Collider2D enemy)
    {
        if (!echoObject || !echoObject.Caster) return;
        Hit(echoObject, enemy, WithReaction(echoObject.Caster, HitData(0), bonusPerStatus * StatusCount(enemy)));
    }

    /// <summary>After each bounce, redirect toward the nearest target in front of the new direction.</summary>
    public override void HandleObjectEvent(SkillObject echoObject, string eventName)
    {
        if (echoObject is null) throw new System.ArgumentNullException(nameof(echoObject));
        if (eventName != SkillEvents.Bounce) { base.HandleObjectEvent(echoObject, eventName); return; }
        foreach (Collider2D nextTarget in Targets.Nearest(echoObject.Position, 5, retargetRange, echoObject.Caster ? echoObject.Caster.transform : null))
        {
            Vector2 to = (Vector2)nextTarget.transform.position - echoObject.Position;
            if (Vector2.Dot(to, echoObject.Direction) <= 0) continue;
            echoObject.Direction = to.normalized;
            break;
        }
    }
}
