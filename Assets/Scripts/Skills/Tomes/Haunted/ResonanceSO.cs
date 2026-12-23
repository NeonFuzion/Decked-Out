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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.BeamOpens:
                skillManager.Set(FocusKey, 0f);
                skillManager.Set(LastTickKey, Time.time);
                skillManager.Set(StartKey, Time.time);
                skillManager.Play(loopClip);
                break;

            case SkillEvents.BeamTick:
                // Aim follows the mouse while channelling.
                Vector2 mouse = MainCamera.MouseWorldPosition();
                var near = Targets.Nearest(mouse, 1, aimRadius, skillManager.transform);
                Collider2D target = near.Count > 0 ? near[0] : null;

                float elapsed = Time.time - skillManager.Get(LastTickKey, Time.time);
                skillManager.Set(LastTickKey, Time.time);
                float focus = target && target == skillManager.Get<Collider2D>(TargetKey) ? skillManager.Get(FocusKey, 0f) + elapsed : 0f;
                skillManager.Set(FocusKey, focus);
                skillManager.Set(TargetKey, target);

                if (target)
                {
                    float multiplier = Mathf.Min(1 + growthPerSecond * focus, maxMultiplier);
                    SpawnVisual(skillManager, beamEffect, target.transform.position, 0, 0.2f);
                    Hit(skillManager, target, HitData(0).Scaled(multiplier));
                    Lifesteal(skillManager, baseLifesteal * multiplier);
                }
                if (skillManager.Flag(ReleasedKey) || Time.time - skillManager.Get(StartKey, 0f) >= maxChannel) skillManager.Play(endClip);
                break;

            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;

            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnRelease(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.Set(ReleasedKey, true);
    }
}
