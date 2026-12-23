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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.TethersLatch:
                List<Collider2D> targets = Targets.Nearest(skillManager.Position, maxTargets, range, skillManager.transform);
                List<SkillObject> tethers = new ();
                foreach (Collider2D target in targets)
                {
                    SkillObject tether = SpawnObject(skillManager, waterTether, target.transform.position);
                    tether.Kind = "tether";
                    tether.Attached = target.transform;
                    tethers.Add(tether);
                }
                skillManager.Set(TargetsKey, targets);
                skillManager.Set(TethersKey, tethers);
                skillManager.Set(EndKey, Time.time + window);
                skillManager.Play(holdClip);
                break;
            case SkillEvents.Holding:
                if (skillManager.Flag(RecastKey) || Time.time >= skillManager.Get(EndKey, 0f)) skillManager.Play(pullClip);
                break;
            case SkillEvents.Yank:
                List<Collider2D> pulled = skillManager.Get<List<Collider2D>>(TargetsKey);
                pulled?.RemoveAll(pulledTarget => !pulledTarget);
                Pull(pulled, skillManager.Position, skillManager.Flag(RecastKey) ? strongPull : weakPull);
                Hit(skillManager, pulled, HitData(0));
                ReleaseTethers(skillManager);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnRecast(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.Set(RecastKey, true);
    }

    public override void OnCastEnded(SkillManager skillManager) => ReleaseTethers(skillManager);

    void ReleaseTethers(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        List<SkillObject> tethers = skillManager.Get<List<SkillObject>>(TethersKey);
        if (tethers == null) return;
        foreach (SkillObject target in tethers) if (target) target.Release();
        skillManager.Remove(TethersKey);
    }
}
