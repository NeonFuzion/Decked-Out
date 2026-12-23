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
    [SerializeField] float maxDuration = 3.5f, manaPerTick = 2f, tickRadius = 1.2f, minimumCooldown = 2f;
    [Tooltip("Extra move speed while flying (0.6 = +60%). Shows in the player's buff row.")]
    [SerializeField] float flightSpeedBonus = 0.6f;

    const string StartKey = "start", CancelKey = "cancelled", FlyingKey = "flying", FlightTimeKey = "flightTime", SpeedKey = "speed";

    public override float MaxCastTime => maxDuration + 3f;

    /// <summary>You fly around while levitating.</summary>
    public override bool AllowsMovement => true;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.LiftOff:
                skillManager.Player.SetFlying(true);
                skillManager.Set(FlyingKey, true);
                if (flightSpeedBonus != 0) skillManager.Set(SpeedKey, BuffWhile(skillManager, skillManager.Player.Stats.MoveSpeed, flightSpeedBonus));
                skillManager.Set(StartKey, Time.time);
                skillManager.Play(loopClip);
                break;
            case SkillEvents.FlyingTick:
                float flightTime = Time.time - skillManager.Get(StartKey, Time.time);
                skillManager.Set(FlightTimeKey, flightTime);
                bool paid = Drain(skillManager, CombatResource.Mana, manaPerTick);
                Hit(skillManager, Targets.Circle(skillManager.Position, tickRadius, skillManager.transform), HitData(0));
                if (!paid || skillManager.Flag(CancelKey) || flightTime >= maxDuration) skillManager.Play(endClip);
                break;
            case SkillEvents.Land:
                Land(skillManager);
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
        skillManager.Set(CancelKey, true);
    }

    public override void OnCastEnded(SkillManager skillManager) => Land(skillManager);

    void Land(SkillManager skillManager)
    {
        if (!skillManager.Flag(FlyingKey)) return;
        skillManager.Set(FlyingKey, false);
        skillManager.Player.SetFlying(false);
        RemoveBuff(skillManager, skillManager.Get<StatBoost>(SpeedKey));
        skillManager.Remove(SpeedKey);
    }

    /// <summary>Longer flight = longer cooldown, up to the tome's Cooldown.</summary>
    public override void SetCooldown(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        float share = Mathf.Clamp01(skillManager.Get(FlightTimeKey, 0f) / maxDuration);
        skillManager.SetCooldown(this, Mathf.Lerp(minimumCooldown, Cooldown, share));
    }
}
