using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Defibrillate (Lightning, Magic, Support): costs 10% of current HP.
/// While Stunned: break the stun and gain move speed. Otherwise: clear your debuffs and cut 30% off all cooldowns.
/// Can be started while Stunned. Clip DefibrillateCast: Shock, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Defibrillate")]
public class DefibrillateSO : SkillTomeSO
{
    [SerializeField] GameObject shockEffect;
    [SerializeField] float healthCost = 0.1f, moveSpeedBonus = 0.4f, moveSpeedDuration = 3f, cooldownReduction = 0.3f;

    public override bool UsableWhileStunned => true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Shock:
                SpawnVisual(sm, shockEffect, sm.Position, 0, 0.5f);
                if (sm.TryGetComponent(out Health health)) health.LoseHealth(Mathf.RoundToInt(health.HP * healthCost));

                DebuffManager debuffs = sm.Player.DebuffManager;
                if (debuffs && debuffs.IsStunned)
                {
                    foreach (Debuff d in new List<Debuff>(debuffs.ActiveDebuffs))
                        if (d is ControlDebuff control && control.Effect == ControlEffect.Stunned) debuffs.RemoveDebuff(d);
                    Buff(sm, PlayerStat.MoveSpeed, moveSpeedBonus, moveSpeedDuration);
                }
                else
                {
                    if (debuffs) debuffs.ClearDebuffs();
                    ReduceCooldowns(sm, cooldownReduction);
                }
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
