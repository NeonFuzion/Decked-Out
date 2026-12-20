using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Comet (Fire, Physical, Melee): cloaked in flames, chain-dash between enemies, burning each one.
/// You can't be knocked back meanwhile (the player has no stagger bar, so stagger immunity = knockback immunity here).
/// Damage Stagger Pairs: [0] hit (damage High, stagger Med, status Burned).
/// Clips: CometCast (FlamesIgnite), CometDash (Launch, Strike; replayed per target), CometEnd (FlamesFade, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Comet")]
public class CometSO : SkillTomeSO
{
    [SerializeField] string dashClip = "CometDash", endClip = "CometEnd";
    [SerializeField] int jumps = 4;
    [SerializeField] float firstTargetRange = 6f, jumpRange = 5f, dashTime = 0.15f, stopDistance = 0.7f;

    const string TargetsKey = "targets", IndexKey = "index";

    public override float MaxCastTime => 4f + jumps * 1.5f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        List<Collider2D> targets = sm.Get<List<Collider2D>>(TargetsKey);
        int index = sm.Get(IndexKey, 0);

        switch (eventName)
        {
            case SkillEvents.FlamesIgnite:
                sm.OverrideMovement(true);
                List<Collider2D> first = Targets.Nearest(sm.Position, 1, firstTargetRange, sm.transform);
                targets = first.Count > 0 ? Targets.Chain(first[0], jumps, jumpRange, sm.transform) : new List<Collider2D>();
                sm.Set(TargetsKey, targets);
                sm.Set(IndexKey, 0);
                sm.Play(targets.Count > 0 ? dashClip : endClip);
                break;

            case SkillEvents.Launch:
                if (targets == null || index >= targets.Count || !targets[index]) break;
                Vector2 to = targets[index].transform.position;
                Vector2 dir = (to - sm.Position).normalized;
                sm.DashTo(to - dir * stopDistance, dashTime);
                break;

            case SkillEvents.Strike:
                if (targets != null && index < targets.Count && targets[index]) Hit(sm, targets[index], HitData(0));
                sm.Set(IndexKey, ++index);
                sm.Play(targets != null && index < targets.Count ? dashClip : endClip);
                break;

            case SkillEvents.FlamesFade:
                break;

            case SkillEvents.Recovery:
                sm.EndSkill();
                break;

            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    /// <summary>No knockback while the flames are up.</summary>
    public override bool ModifyIncoming(SkillManager sm, ref AttackData hit)
    {
        hit = new AttackData(hit.Element, hit.Origin, hit.Damage, hit.Stagger, 0, hit.DebuffData, hit.Attacker, hit.AttackType, hit.DefensePenetration, hit.IsRanged);
        return true;
    }
}
