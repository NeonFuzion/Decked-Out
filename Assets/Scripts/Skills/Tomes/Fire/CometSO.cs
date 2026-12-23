using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Comet (Fire, Physical, Melee): cloaked in flames, chain-dash between enemies, burning each one.
/// You can't be knocked back meanwhile (the player has no stagger bar, so stagger immunity = knockback immunity here).
/// Damage Stagger Pairs: [0] hit (damage High, stagger Med, status Burned).
/// Clips: CometCast (FlamesIgnite), CometDash (Launch; replayed per target), CometEnd (FlamesFade, Recovery).
/// Each dash strikes its enemy when it arrives, then the next dash starts; enemies that died meanwhile are skipped.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Comet")]
public class CometSO : SkillTomeSO
{
    [SerializeField] string dashClip = "CometDash", endClip = "CometEnd";
    [SerializeField] int jumps = 4;
    [SerializeField] float firstTargetRange = 6f, jumpRange = 5f, dashTime = 0.15f, stopDistance = 0.7f;

    const string TargetsKey = "targets", IndexKey = "index", DashingKey = "dashing";

    public override float MaxCastTime => 4f + jumps * 1.5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));

        switch (eventName)
        {
            case SkillEvents.FlamesIgnite:
                List<Collider2D> first = Targets.Nearest(skillManager.Position, 1, firstTargetRange, skillManager.transform);
                List<Collider2D> targets = first.Count > 0 ? Targets.Chain(first[0], jumps, jumpRange, skillManager.transform) : new List<Collider2D>();
                skillManager.Set(TargetsKey, targets);
                skillManager.Set(IndexKey, 0);
                if (targets.Count == 0) SpawnSmoke(skillManager, skillManager.Position + skillManager.AimDirection * 0.8f);   // nothing to dash at
                Next(skillManager);
                break;

            case SkillEvents.Launch:
                Launch(skillManager);
                break;

            case SkillEvents.Strike:
                // The strike lands when the dash arrives (see Launch); the clip's keyframe isn't needed.
                break;

            case SkillEvents.FlamesFade:
                break;

            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;

            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    /// <summary>Plays the dash clip for the next living target, or the end clip when there are none left.</summary>
    void Next(SkillManager skillManager)
    {
        List<Collider2D> targets = skillManager.Get<List<Collider2D>>(TargetsKey);
        int index = skillManager.Get(IndexKey, 0);
        while (targets != null && index < targets.Count && !IsAlive(targets[index])) index++;   // died meanwhile
        skillManager.Set(IndexKey, index);
        skillManager.Set(DashingKey, false);
        skillManager.Play(targets != null && index < targets.Count ? dashClip : endClip);
    }

    void Launch(SkillManager skillManager)
    {
        if (skillManager.Flag(DashingKey)) return;   // one dash per target
        List<Collider2D> targets = skillManager.Get<List<Collider2D>>(TargetsKey);
        int index = skillManager.Get(IndexKey, 0);
        if (targets == null || index >= targets.Count || !IsAlive(targets[index])) { Next(skillManager); return; }

        skillManager.Set(DashingKey, true);
        Collider2D target = targets[index];
        Vector2 to = target.bounds.center;
        Vector2 offset = to - skillManager.Position;
        Vector2 stop = offset.magnitude > stopDistance ? to - offset.normalized * stopDistance : skillManager.Position;
        skillManager.DashTo(stop, dashTime, 0.6f, null, () => Arrive(skillManager, target));
    }

    void Arrive(SkillManager skillManager, Collider2D target)
    {
        if (!skillManager || skillManager.ActiveSkill != this) return;   // the cast was cut short mid-dash
        if (IsAlive(target)) Hit(skillManager, target, HitData(0));
        skillManager.Set(IndexKey, skillManager.Get(IndexKey, 0) + 1);
        Next(skillManager);
    }

    static bool IsAlive(Collider2D target)
    {
        if (!target || !target.gameObject.activeInHierarchy) return false;
        Health health = target.GetComponentInParent<Health>();
        return !health || !health.IsDead;
    }

    /// <summary>No knockback while the flames are up.</summary>
    public override bool ModifyIncoming(SkillManager skillManager, ref AttackData hit)
    {
        hit = new AttackData(hit.Element, hit.Origin, hit.Damage, hit.Stagger, 0, hit.DebuffData, hit.Attacker, hit.AttackType, hit.DefensePenetration, hit.IsRanged);
        return true;
    }
}
