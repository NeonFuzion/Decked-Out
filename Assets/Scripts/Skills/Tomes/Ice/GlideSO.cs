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
    [SerializeField] float duration = 4f, moveSpeedBonus = 0.8f;
    [Tooltip("Multiplies the player's turn speed while gliding (0.67 = a third slower).")]
    [SerializeField] float turnSpeedMultiplier = 0.67f;
    [Tooltip("Degrees per second the glide turns toward your move input, times the player's turn speed.")]
    [SerializeField] float turnSpeed = 180f;
    [SerializeField] float manaPerTick = 2f, slowRadius = 2.5f, tickRadius = 1.5f;
    [SerializeField] DebuffData slow;
    [Tooltip("Upgrade A: damage nearby enemies every tick (Damage Stagger Pairs[0]).")]
    [SerializeField] bool upgradeA;

    const string EndKey = "endTime", CancelKey = "cancelled", HeadingKey = "heading", SpeedBuffKey = "speedBuff", TurnKey = "turnSlowed";

    public override float MaxCastTime => duration + 3f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.IceForms:
                skillManager.OverrideMovement(true);
                skillManager.Set(HeadingKey, skillManager.Player.Movement.sqrMagnitude > 0 ? skillManager.Player.Movement.normalized : skillManager.AimDirection);
                skillManager.Set(SpeedBuffKey, BuffWhile(skillManager, skillManager.Player.Stats.MoveSpeed, moveSpeedBonus));
                skillManager.Player.AddTurnSpeedModifier(turnSpeedMultiplier);
                skillManager.Set(TurnKey, true);
                skillManager.Set(EndKey, Time.time + duration);
                skillManager.Play(loopClip);
                break;

            case SkillEvents.GlidingTick:
                bool paid = Drain(skillManager, CombatResource.Mana, manaPerTick);
                Apply(Targets.Circle(skillManager.Position, slowRadius, skillManager.transform), slow);
                if (upgradeA) Hit(skillManager, Targets.Circle(skillManager.Position, tickRadius, skillManager.transform), HitData(0));
                if (!paid || skillManager.Flag(CancelKey) || Time.time >= skillManager.Get(EndKey, 0f)) skillManager.Play(endClip);
                break;

            case SkillEvents.IceMelts:
                RemoveBuffs(skillManager);
                break;

            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;

            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    /// <summary>The skill steers: move input only turns the glide, slowly.</summary>
    public override void UpdateCast(SkillManager skillManager)
    {
        if (!skillManager.Has(HeadingKey) || !skillManager.Movement) return;
        Vector2 heading = skillManager.Get(HeadingKey, skillManager.AimDirection);
        Vector2 input = skillManager.Player.Movement;
        if (input.sqrMagnitude > 0.01f)
        {
            float maxTurn = turnSpeed * skillManager.Player.TurnSpeed * Mathf.Deg2Rad * Time.deltaTime;
            heading = Vector3.RotateTowards(heading, input.normalized, maxTurn, 0);
            skillManager.Set(HeadingKey, heading);
        }
        skillManager.Movement.SetMovementDirection(heading);
    }

    public override void OnRecast(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.Set(CancelKey, true);
    }

    public override void OnCastEnded(SkillManager skillManager) => RemoveBuffs(skillManager);

    void RemoveBuffs(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        RemoveBuff(skillManager, skillManager.Get<StatBoost>(SpeedBuffKey));
        if (skillManager.Flag(TurnKey)) skillManager.Player.RemoveTurnSpeedModifier(turnSpeedMultiplier);   // once, even if called twice
        skillManager.Remove(SpeedBuffKey);
        skillManager.Remove(TurnKey);
    }
}
