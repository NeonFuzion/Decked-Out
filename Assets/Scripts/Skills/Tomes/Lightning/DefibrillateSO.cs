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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.Shock:
                SpawnVisual(skillManager, shockEffect, skillManager.Position, 0, 0.5f);
                if (skillManager.TryGetComponent(out Health health)) health.LoseHealth(Mathf.RoundToInt(health.HP * healthCost));

                DebuffManager debuffs = skillManager.Player.DebuffManager;
                if (debuffs && debuffs.IsStunned)
                {
                    foreach (Debuff debuff in new List<Debuff>(debuffs.ActiveDebuffs))
                        if (debuff is ControlDebuff control && control.Effect == ControlEffect.Stunned) debuffs.RemoveDebuff(debuff);
                    Buff(skillManager, skillManager.Player.Stats.MoveSpeed, moveSpeedBonus, moveSpeedDuration);
                }
                else
                {
                    if (debuffs) debuffs.ClearDebuffs();
                    ReduceCooldowns(skillManager, cooldownReduction);
                }
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }
}
