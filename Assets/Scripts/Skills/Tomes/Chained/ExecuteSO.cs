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

    public override bool CanStart(SkillManager skillManager) => FindStunned(skillManager);

    Collider2D FindStunned(SkillManager skillManager)
    {
        Collider2D target = AimTarget(skillManager, aimRadius);
        return target && target.TryGetComponent(out Enemy enemy) && enemy.IsStaggered ? target : null;
    }

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.FinishingBlow:
                Collider2D target = FindStunned(skillManager) ?? AimTarget(skillManager, aimRadius);
                if (!target) break;
                AttackBaseData hit = HitData(0);
                if (target.TryGetComponent(out Health health))
                {
                    int bonus = Mathf.RoundToInt(missingHealthShare * (health.MaxHP - health.HP));
                    hit = new AttackBaseData(hit.Damage + bonus, hit.Stagger, hit.Knockback, hit.DebuffData);   // copy, tome data unchanged
                }
                skillManager.Set(LandedKey, Hit(skillManager, target, hit).Any);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void SetCooldown(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.SetCooldown(this, skillManager.Flag(LandedKey) ? Cooldown * landedCooldownMultiplier : Cooldown);
    }
}
