using UnityEngine;

/// <summary>
/// Siphon (Nature, Physical, Support): latch vines onto the enemy with the most HP, draining it as lifesteal.
/// (Enemies have no buffs yet, so "removes their buffs" does nothing for now.)
/// Damage Stagger Pairs: [0] tick (damage Low, stagger Low).
/// Clips: SiphonCast (VinesLatchOn), SiphonLoop (DrainTick, looping), SiphonEnd (Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Siphon")]
public class SiphonSO : SkillTomeSO
{
    [SerializeField] string loopClip = "SiphonLoop", endClip = "SiphonEnd";
    [SerializeField] GameObject vines;
    [SerializeField] float range = 7f, duration = 3f, lifesteal = 0.5f;

    const string TargetKey = "target", VinesKey = "vines", EndKey = "endTime";

    public override float MaxCastTime => duration + 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.VinesLatchOn:
                Collider2D target = Targets.HighestHP(sm.Position, range, sm.transform);
                if (!target) { sm.Play(endClip); break; }
                SkillObject v = SpawnObject(sm, vines, target.transform.position);
                v.Kind = "vines";
                v.Attached = target.transform;
                sm.Set(TargetKey, target);
                sm.Set(VinesKey, v);
                sm.Set(EndKey, Time.time + duration);
                sm.Play(loopClip);
                break;
            case SkillEvents.DrainTick:
                Collider2D t = sm.Get<Collider2D>(TargetKey);
                if (t)
                {
                    Hit(sm, t, HitData(0));
                    Lifesteal(sm, lifesteal);
                }
                if (!t || Time.time >= sm.Get(EndKey, 0f)) sm.Play(endClip);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        SkillObject v = sm.Get<SkillObject>(VinesKey);
        if (v) v.Release();
    }
}
