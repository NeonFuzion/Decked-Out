using UnityEngine;

/// <summary>
/// Execute (Chained, Physical, Melee): only against a stunned or staggered aimed enemy. High damage plus 60% of its
/// missing HP; landing it halves the cooldown.
/// Damage Stagger Pairs: [0] hit (damage High, stagger High).
/// Clip ExecuteCast: FinishingBlow, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Execute")]
public class ExecuteSO : SkillTomeSO
{
    [SerializeField] float missingHealthShare = 0.6f, landedCooldownMultiplier = 0.5f, aimRadius = 2.5f;

    const string LandedKey = "landed";

    public override bool CanStart(SkillManager sm) => FindStunned(sm);

    Collider2D FindStunned(SkillManager sm)
    {
        Collider2D target = AimTarget(sm, aimRadius);
        return target && target.TryGetComponent(out Enemy enemy) && enemy.IsStaggered ? target : null;
    }

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.FinishingBlow:
                Collider2D target = FindStunned(sm) ?? AimTarget(sm, aimRadius);
                if (!target) break;
                AttackBaseData hit = HitData(0);
                if (target.TryGetComponent(out Health health))
                {
                    int bonus = Mathf.RoundToInt(missingHealthShare * (health.MaxHP - health.HP));
                    hit = new AttackBaseData(hit.Damage + bonus, hit.Stagger, hit.Knockback, hit.DebuffData);   // copy, tome data unchanged
                }
                sm.Set(LandedKey, Hit(sm, target, hit).Any);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void SetCooldown(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.SetCooldown(this, sm.Flag(LandedKey) ? Cooldown * landedCooldownMultiplier : Cooldown);
    }
}
