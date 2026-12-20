using UnityEngine;

/// <summary>
/// Nourish (Nature, Magic, Support): 3 charges (set Charges = 3 on the asset), each with its own short cooldown.
/// Heal a little and gain move speed; healing beyond max HP becomes a shield.
/// Clip NourishCast: Bloom, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Nourish")]
public class NourishSO : SkillTomeSO
{
    [SerializeField] GameObject bloomEffect;
    [SerializeField] int healAmount = 10;
    [SerializeField] float moveSpeedBonus = 0.25f, moveSpeedDuration = 3f, shieldDuration = 6f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Bloom:
                SpawnVisual(sm, bloomEffect, sm.Position, 0, 0.6f);
                int overflow = HealSelf(sm, healAmount);
                Buff(sm, PlayerStat.MoveSpeed, moveSpeedBonus, moveSpeedDuration);
                if (overflow > 0) Shield(sm, overflow, shieldDuration);   // no allies yet, so overflow always shields
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }
}
