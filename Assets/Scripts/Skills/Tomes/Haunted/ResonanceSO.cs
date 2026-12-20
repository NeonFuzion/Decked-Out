using UnityEngine;

/// <summary>
/// Resonance (Haunted, Magic, Ranged): hold to channel a beam at the aimed enemy; damage and lifesteal grow the longer
/// you stay on the same enemy. Release to stop.
/// Damage Stagger Pairs: [0] tick (base damage Low, stagger Med).
/// Clips: ResonanceCast (BeamOpens), ResonanceLoop (BeamTick, looping while held), ResonanceEnd (Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Resonance")]
public class ResonanceSO : SkillTomeSO
{
    [SerializeField] string loopClip = "ResonanceLoop", endClip = "ResonanceEnd";
    [SerializeField] GameObject beamEffect;
    [SerializeField] float maxChannel = 8f, growthPerSecond = 0.5f, maxMultiplier = 4f, baseLifesteal = 0.1f, aimRadius = 3f;

    const string FocusKey = "focusTime", LastTickKey = "lastTick", TargetKey = "target", ReleasedKey = "released", StartKey = "start";

    public override float MaxCastTime => maxChannel + 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BeamOpens:
                sm.Set(FocusKey, 0f);
                sm.Set(LastTickKey, Time.time);
                sm.Set(StartKey, Time.time);
                sm.Play(loopClip);
                break;

            case SkillEvents.BeamTick:
                // Aim follows the mouse while channelling.
                Vector2 mouse = MainCamera.MouseWorldPosition();
                var near = Targets.Nearest(mouse, 1, aimRadius, sm.transform);
                Collider2D target = near.Count > 0 ? near[0] : null;

                float dt = Time.time - sm.Get(LastTickKey, Time.time);
                sm.Set(LastTickKey, Time.time);
                float focus = target && target == sm.Get<Collider2D>(TargetKey) ? sm.Get(FocusKey, 0f) + dt : 0f;
                sm.Set(FocusKey, focus);
                sm.Set(TargetKey, target);

                if (target)
                {
                    float multiplier = Mathf.Min(1 + growthPerSecond * focus, maxMultiplier);
                    SpawnVisual(sm, beamEffect, target.transform.position, 0, 0.2f);
                    Hit(sm, target, HitData(0).Scaled(multiplier));
                    Lifesteal(sm, baseLifesteal * multiplier);
                }
                if (sm.Flag(ReleasedKey) || Time.time - sm.Get(StartKey, 0f) >= maxChannel) sm.Play(endClip);
                break;

            case SkillEvents.Recovery:
                sm.EndSkill();
                break;

            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnRelease(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.Set(ReleasedKey, true);
    }
}
