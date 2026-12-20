using UnityEngine;

/// <summary>
/// Levitate (Wind, Magic, Support): fly over enemies (melee hits miss), dealing small damage below you.
/// Recast to land early; a shorter flight means a shorter cooldown.
/// Damage Stagger Pairs: [0] tick (damage Low, stagger None).
/// Clips: LevitateCast (LiftOff), LevitateLoop (FlyingTick, looping), LevitateEnd (Land, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Levitate")]
public class LevitateSO : SkillTomeSO
{
    [SerializeField] string loopClip = "LevitateLoop", endClip = "LevitateEnd";
    [SerializeField] float maxDuration = 6f, manaPerTick = 2f, tickRadius = 1.2f, minimumCooldown = 2f;

    const string StartKey = "start", CancelKey = "cancelled", FlyingKey = "flying", FlightTimeKey = "flightTime";

    public override float MaxCastTime => maxDuration + 3f;

    /// <summary>You fly around while levitating.</summary>
    public override bool AllowsMovement => true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.LiftOff:
                sm.Player.SetFlying(true);
                sm.Set(FlyingKey, true);
                sm.Set(StartKey, Time.time);
                sm.Play(loopClip);
                break;
            case SkillEvents.FlyingTick:
                float flightTime = Time.time - sm.Get(StartKey, Time.time);
                sm.Set(FlightTimeKey, flightTime);
                bool paid = Drain(sm, CombatResource.Mana, manaPerTick);
                Hit(sm, Targets.Circle(sm.Position, tickRadius, sm.transform), HitData(0));
                if (!paid || sm.Flag(CancelKey) || flightTime >= maxDuration) sm.Play(endClip);
                break;
            case SkillEvents.Land:
                Land(sm);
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
        sm.Set(CancelKey, true);
    }

    public override void OnCastEnded(SkillManager sm) => Land(sm);

    void Land(SkillManager sm)
    {
        if (!sm.Flag(FlyingKey)) return;
        sm.Set(FlyingKey, false);
        sm.Player.SetFlying(false);
    }

    /// <summary>Longer flight = longer cooldown, up to the tome's Cooldown.</summary>
    public override void SetCooldown(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        float share = Mathf.Clamp01(sm.Get(FlightTimeKey, 0f) / maxDuration);
        sm.SetCooldown(this, Mathf.Lerp(minimumCooldown, Cooldown, share));
    }
}
