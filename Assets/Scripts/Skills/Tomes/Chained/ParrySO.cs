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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.Brace:
                sm.Set(ParriedKey, false);
                sm.Set(EndKey, Time.time + window);
                sm.Play(holdClip);
                break;
            case SkillEvents.Holding:
                if (sm.Flag(ParriedKey)) sm.Play(riposteClip);
                else if (Time.time >= sm.Get(EndKey, 0f)) sm.Play(endClip);
                break;
            case SkillEvents.Riposte:
                if (!sm.Flag(ParriedKey)) break;
                GameObject attacker = sm.Get<GameObject>(AttackerKey);
                if (attacker && attacker.TryGetComponent(out Collider2D c)) Hit(sm, c, HitData(0));
                sm.Player.IncrementResource(CombatResource.Adrenaline, adrenalineGain);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override bool ModifyIncoming(SkillManager sm, ref AttackData hit)
    {
        if (hit.IsRanged || sm.Flag(ParriedKey) || Time.time >= sm.Get(EndKey, 0f)) return true;
        sm.Set(ParriedKey, true);
        sm.Set(AttackerKey, hit.Attacker);
        return false;   // negated
    }
}
