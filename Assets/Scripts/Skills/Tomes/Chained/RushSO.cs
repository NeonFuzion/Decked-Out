using UnityEngine;

/// <summary>
/// Rush (Chained, Physical, Melee): dash to the aimed enemy from far away, hitting everything you pass through,
/// then strike it. I-frames and a large defense buff during the rush.
/// Damage Stagger Pairs: [0] strike (damage Low, stagger Med), [1] pass-through (damage High, stagger Med).
/// Clip RushCast: LockOn, Dash, Strike, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Rush")]
public class RushSO : SkillTomeSO
{
    [SerializeField] float maxRange = 12f, dashTime = 0.25f, stopDistance = 0.8f, defenseBonus = 1.5f, passRadius = 0.7f;

    const string TargetKey = "target", BuffKey = "defense";

    public override bool CanStart(SkillManager skillManager) => AimTarget(skillManager, 3f, maxRange);

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        Collider2D target = skillManager.Get<Collider2D>(TargetKey);
        switch (eventName)
        {
            case SkillEvents.LockOn:
                target = AimTarget(skillManager, 3f, maxRange);
                if (!target) { skillManager.EndSkill(); break; }
                skillManager.Set(TargetKey, target);
                skillManager.OverrideMovement(true);
                skillManager.SetInvincible(true);
                skillManager.Set(BuffKey, BuffWhile(skillManager, skillManager.Player.Stats.Defense, defenseBonus));
                break;
            case SkillEvents.Dash:
                if (!target) break;
                Vector2 to = target.transform.position;
                Vector2 direction = (to - skillManager.Position).normalized;
                skillManager.DashTo(to - direction * stopDistance, dashTime, passRadius, passedTarget =>
                {
                    if (passedTarget != target) Hit(skillManager, passedTarget, HitData(1));
                });
                break;
            case SkillEvents.Strike:
                if (target) Hit(skillManager, target, HitData(0));
                skillManager.SetInvincible(false);
                RemoveDefense(skillManager);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager skillManager) => RemoveDefense(skillManager);

    void RemoveDefense(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        RemoveBuff(skillManager, skillManager.Get<StatBoost>(BuffKey));
        skillManager.Remove(BuffKey);
    }
}
