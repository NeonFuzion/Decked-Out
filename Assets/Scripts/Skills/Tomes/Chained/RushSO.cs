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

    public override bool CanStart(SkillManager sm) => AimTarget(sm, 3f, maxRange);

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        Collider2D target = sm.Get<Collider2D>(TargetKey);
        switch (eventName)
        {
            case SkillEvents.LockOn:
                target = AimTarget(sm, 3f, maxRange);
                if (!target) { sm.EndSkill(); break; }
                sm.Set(TargetKey, target);
                sm.OverrideMovement(true);
                sm.SetInvincible(true);
                sm.Set(BuffKey, BuffWhile(sm, PlayerStat.Defense, defenseBonus));
                break;
            case SkillEvents.Dash:
                if (!target) break;
                Vector2 to = target.transform.position;
                Vector2 dir = (to - sm.Position).normalized;
                sm.DashTo(to - dir * stopDistance, dashTime, passRadius, c =>
                {
                    if (c != target) Hit(sm, c, HitData(1));
                });
                break;
            case SkillEvents.Strike:
                if (target) Hit(sm, target, HitData(0));
                sm.SetInvincible(false);
                RemoveDefense(sm);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager sm) => RemoveDefense(sm);

    void RemoveDefense(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        RemoveBuff(sm, sm.Get<StatBoost>(BuffKey));
        sm.Remove(BuffKey);
    }
}
