using UnityEngine;

/// <summary>
/// Siphon (Nature, Physical, Support): latch vines onto the enemy with the most HP, draining it as lifesteal.
/// (Enemies have no buffs yet, so "removes their buffs" does nothing for now.)
/// Disruption Attack: feeds on afflictions. Lifesteal grows with each different status on the target.
/// Damage Stagger Pairs: [0] tick (damage Low, stagger Low).
/// Clips: SiphonCast (VinesLatchOn), SiphonLoop (DrainTick, looping), SiphonEnd (Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Siphon")]
public class SiphonSO : DisruptionAttackSO
{
    [Tooltip("Extra lifesteal per different status on the target (0.2 = +20% of the base), scaled by Disruption Affinity.")]
    [SerializeField] float lifestealPerStatus = 0.2f;
    [SerializeField] string loopClip = "SiphonLoop", endClip = "SiphonEnd";
    [SerializeField] GameObject vines;
    [SerializeField] float range = 7f, duration = 3f, lifesteal = 0.5f;

    const string TargetKey = "target", VinesKey = "vines", EndKey = "endTime";

    public override float MaxCastTime => duration + 3f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.VinesLatchOn:
                Collider2D target = Targets.HighestHP(skillManager.Position, range, skillManager.transform);
                if (!target) { skillManager.Play(endClip); break; }
                SkillObject vinesObject = SpawnObject(skillManager, vines, target.transform.position);
                vinesObject.Kind = "vines";
                vinesObject.Attached = target.transform;
                skillManager.Set(TargetKey, target);
                skillManager.Set(VinesKey, vinesObject);
                skillManager.Set(EndKey, Time.time + duration);
                skillManager.Play(loopClip);
                break;
            case SkillEvents.DrainTick:
                Collider2D tetheredTarget = skillManager.Get<Collider2D>(TargetKey);
                if (tetheredTarget)
                {
                    int statuses = StatusCount(tetheredTarget);   // read before the hit, which may add or end statuses
                    Hit(skillManager, tetheredTarget, HitData(0));
                    Lifesteal(skillManager, lifesteal * (1 + Disrupt(skillManager, lifestealPerStatus * statuses)));
                }
                if (!tetheredTarget || Time.time >= skillManager.Get(EndKey, 0f)) skillManager.Play(endClip);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject vinesObject = skillManager.Get<SkillObject>(VinesKey);
        if (vinesObject) vinesObject.Release();
    }
}
