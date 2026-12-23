using UnityEngine;

/// <summary>
/// Parry (Chained, Physical, Melee): brace for a short window. A melee hit during it is negated, and you riposte:
/// a heavy stagger on the attacker, plus Adrenaline.
/// Damage Stagger Pairs: [0] riposte (damage Low, stagger VeryHigh).
/// Clips: ParryBrace (Brace), ParryHold (Holding, looping), ParryRiposte or ParryEnd (Riposte, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Parry")]
public class ParrySO : SkillTomeSO
{
    [SerializeField] string holdClip = "ParryHold", riposteClip = "ParryRiposte", endClip = "ParryEnd";
    [SerializeField] float window = 0.5f, adrenalineGain = 20f;

    const string EndKey = "endTime", ParriedKey = "parried", AttackerKey = "attacker";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.Brace:
                skillManager.Set(ParriedKey, false);
                skillManager.Set(EndKey, Time.time + window);
                skillManager.Play(holdClip);
                break;
            case SkillEvents.Holding:
                if (skillManager.Flag(ParriedKey)) skillManager.Play(riposteClip);
                else if (Time.time >= skillManager.Get(EndKey, 0f)) skillManager.Play(endClip);
                break;
            case SkillEvents.Riposte:
                if (!skillManager.Flag(ParriedKey)) break;
                GameObject attacker = skillManager.Get<GameObject>(AttackerKey);
                if (attacker && attacker.TryGetComponent(out Collider2D attackerCollider)) Hit(skillManager, attackerCollider, HitData(0));
                skillManager.Player.IncrementResource(CombatResource.Adrenaline, adrenalineGain);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override bool ModifyIncoming(SkillManager skillManager, ref AttackData hit)
    {
        if (hit.IsRanged || skillManager.Flag(ParriedKey) || Time.time >= skillManager.Get(EndKey, 0f)) return true;
        skillManager.Set(ParriedKey, true);
        skillManager.Set(AttackerKey, hit.Attacker);
        return false;   // negated
    }
}
