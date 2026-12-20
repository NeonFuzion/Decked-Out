using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Riptide (Water, Magic, Ranged): tether up to 3 nearby enemies. Recast within the window to drag them to you hard;
/// otherwise the tethers snap with a weaker pull. Either way they are hit and Dampened.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Med, status Dampened).
/// Clips: RiptideCast (TethersLatch), RiptideHold (Holding, looping), RiptidePull (Yank, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Riptide")]
public class RiptideSO : SkillTomeSO
{
    [SerializeField] string holdClip = "RiptideHold", pullClip = "RiptidePull";
    [SerializeField] GameObject waterTether;
    [SerializeField] int maxTargets = 3;
    [SerializeField] float range = 6f, window = 2.5f, strongPull = 14f, weakPull = 6f;

    const string TargetsKey = "targets", TethersKey = "tethers", EndKey = "endTime", RecastKey = "recast";

    public override float MaxCastTime => window + 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.TethersLatch:
                List<Collider2D> targets = Targets.Nearest(sm.Position, maxTargets, range, sm.transform);
                List<SkillObject> tethers = new ();
                foreach (Collider2D t in targets)
                {
                    SkillObject tether = SpawnObject(sm, waterTether, t.transform.position);
                    tether.Kind = "tether";
                    tether.Attached = t.transform;
                    tethers.Add(tether);
                }
                sm.Set(TargetsKey, targets);
                sm.Set(TethersKey, tethers);
                sm.Set(EndKey, Time.time + window);
                sm.Play(holdClip);
                break;
            case SkillEvents.Holding:
                if (sm.Flag(RecastKey) || Time.time >= sm.Get(EndKey, 0f)) sm.Play(pullClip);
                break;
            case SkillEvents.Yank:
                List<Collider2D> pulled = sm.Get<List<Collider2D>>(TargetsKey);
                pulled?.RemoveAll(c => !c);
                Pull(pulled, sm.Position, sm.Flag(RecastKey) ? strongPull : weakPull);
                Hit(sm, pulled, HitData(0));
                ReleaseTethers(sm);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnRecast(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.Set(RecastKey, true);
    }

    public override void OnCastEnded(SkillManager sm) => ReleaseTethers(sm);

    void ReleaseTethers(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        List<SkillObject> tethers = sm.Get<List<SkillObject>>(TethersKey);
        if (tethers == null) return;
        foreach (SkillObject t in tethers) if (t) t.Release();
        sm.Remove(TethersKey);
    }
}
