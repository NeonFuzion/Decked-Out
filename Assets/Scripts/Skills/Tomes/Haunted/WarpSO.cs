using UnityEngine;

/// <summary>
/// Warp (Haunted, Magic, Support): phase out: invulnerable and Invisible, but no attacks, and cooldowns, Mana regen and
/// HP regen pause. Lasts until you recast. Your first attack after coming back deals +30% damage and +70% stagger.
/// Clips: WarpCast (PhaseOut), WarpIdle (no keyframes, loops until recast), WarpExit (PhaseBackIn, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Warp")]
public class WarpSO : SkillTomeSO
{
    [SerializeField] string idleClip = "WarpIdle", exitClip = "WarpExit";
    [SerializeField] float damageBonus = 1.3f, staggerBonus = 1.7f;
    [Tooltip("The Invisible control debuff asset (its duration is ignored: it lasts until you come back).")]
    [SerializeField] Debuff invisible;

    const string WarpedKey = "warped", ExitingKey = "exiting";

    /// <summary>No time limit: Warp lasts until recast.</summary>
    public override float MaxCastTime => 0;

    /// <summary>You move freely while phased out.</summary>
    public override bool AllowsMovement => true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.PhaseOut:
                PhaseOut(sm);
                sm.Play(idleClip);
                break;
            case SkillEvents.PhaseBackIn:
                PhaseIn(sm);
                sm.Player.SetNextAttackBonus(damageBonus, staggerBonus);   // kept on the Player, outlives the skill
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
        if (!sm.Flag(WarpedKey) || sm.Flag(ExitingKey)) return;
        sm.Set(ExitingKey, true);
        sm.Play(exitClip);
    }

    public override void OnCastEnded(SkillManager sm) => PhaseIn(sm);

    void PhaseOut(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.Set(WarpedKey, true);
        sm.SetInvincible(true);
        if (invisible && sm.Player.DebuffManager) sm.Player.DebuffManager.InflictDebuff(invisible, float.MaxValue, 0);
        sm.Player.LockAttacks(true);
        sm.Player.PauseRegen(true);
        if (sm.Hotbar) sm.Hotbar.PauseCooldowns(true);
    }

    void PhaseIn(SkillManager sm)
    {
        if (!sm.Flag(WarpedKey)) return;
        sm.Set(WarpedKey, false);
        sm.SetInvincible(false);
        if (invisible && sm.Player.DebuffManager) sm.Player.DebuffManager.RemoveDebuff(invisible);
        sm.Player.LockAttacks(false);
        sm.Player.PauseRegen(false);
        if (sm.Hotbar) sm.Hotbar.PauseCooldowns(false);
    }
}
