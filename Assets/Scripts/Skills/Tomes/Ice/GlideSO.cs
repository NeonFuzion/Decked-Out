using UnityEngine;

/// <summary>
/// Glide (Ice, Magic, Support): skate on ice for a few seconds, fast but slow to turn, slowing nearby enemies.
/// Recast to stop early. Damage Stagger Pairs: [0] upgrade A tick (damage Low).
/// Clips: GlideCast (IceForms), GlideLoop (GlidingTick, looping), GlideEnd (IceMelts, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Glide")]
public class GlideSO : SkillTomeSO
{
    [SerializeField] string loopClip = "GlideLoop", endClip = "GlideEnd";
    [SerializeField] float duration = 4f, moveSpeedBonus = 0.8f, turnTimeIncrease = 0.5f;
    [Tooltip("Degrees per second the glide turns toward your move input (divided by the TurnTime stat).")]
    [SerializeField] float turnSpeed = 180f;
    [SerializeField] float manaPerTick = 2f, slowRadius = 2.5f, tickRadius = 1.5f;
    [SerializeField] DebuffData slow;
    [Tooltip("Upgrade A: damage nearby enemies every tick (Damage Stagger Pairs[0]).")]
    [SerializeField] bool upgradeA;

    const string EndKey = "endTime", CancelKey = "cancelled", HeadingKey = "heading", SpeedBuffKey = "speedBuff", TurnBuffKey = "turnBuff";

    public override float MaxCastTime => duration + 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.IceForms:
                sm.OverrideMovement(true);
                sm.Set(HeadingKey, sm.Player.Movement.sqrMagnitude > 0 ? sm.Player.Movement.normalized : sm.AimDirection);
                sm.Set(SpeedBuffKey, BuffWhile(sm, PlayerStat.MoveSpeed, moveSpeedBonus));
                sm.Set(TurnBuffKey, BuffWhile(sm, PlayerStat.TurnTime, turnTimeIncrease));
                sm.Set(EndKey, Time.time + duration);
                sm.Play(loopClip);
                break;

            case SkillEvents.GlidingTick:
                bool paid = Drain(sm, CombatResource.Mana, manaPerTick);
                Apply(Targets.Circle(sm.Position, slowRadius, sm.transform), slow);
                if (upgradeA) Hit(sm, Targets.Circle(sm.Position, tickRadius, sm.transform), HitData(0));
                if (!paid || sm.Flag(CancelKey) || Time.time >= sm.Get(EndKey, 0f)) sm.Play(endClip);
                break;

            case SkillEvents.IceMelts:
                RemoveBuffs(sm);
                break;

            case SkillEvents.Recovery:
                sm.EndSkill();
                break;

            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    /// <summary>The skill steers: move input only turns the glide, slowly.</summary>
    public override void UpdateCast(SkillManager sm)
    {
        if (!sm.Has(HeadingKey) || !sm.Movement) return;
        Vector2 heading = sm.Get(HeadingKey, sm.AimDirection);
        Vector2 input = sm.Player.Movement;
        if (input.sqrMagnitude > 0.01f)
        {
            float maxTurn = turnSpeed / sm.Player.TurnTimeMultiplier * Mathf.Deg2Rad * Time.deltaTime;
            heading = Vector3.RotateTowards(heading, input.normalized, maxTurn, 0);
            sm.Set(HeadingKey, heading);
        }
        sm.Movement.SetMovementDirection(heading);
    }

    public override void OnRecast(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.Set(CancelKey, true);
    }

    public override void OnCastEnded(SkillManager sm) => RemoveBuffs(sm);

    void RemoveBuffs(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        RemoveBuff(sm, sm.Get<StatBoost>(SpeedBuffKey));
        RemoveBuff(sm, sm.Get<StatBoost>(TurnBuffKey));
        sm.Remove(SpeedBuffKey);
        sm.Remove(TurnBuffKey);
    }
}
