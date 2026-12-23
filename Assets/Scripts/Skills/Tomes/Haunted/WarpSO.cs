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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.PhaseOut:
                PhaseOut(skillManager);
                skillManager.Play(idleClip);
                break;
            case SkillEvents.PhaseBackIn:
                PhaseIn(skillManager);
                skillManager.Player.SetNextAttackBonus(damageBonus, staggerBonus);   // kept on the Player, outlives the skill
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
        if (!skillManager.Flag(WarpedKey) || skillManager.Flag(ExitingKey)) return;
        skillManager.Set(ExitingKey, true);
        skillManager.Play(exitClip);
    }

    public override void OnCastEnded(SkillManager skillManager) => PhaseIn(skillManager);

    void PhaseOut(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        skillManager.Set(WarpedKey, true);
        skillManager.SetInvincible(true);
        if (invisible && skillManager.Player.DebuffManager) skillManager.Player.DebuffManager.InflictDebuff(invisible, float.MaxValue, 0);
        skillManager.Player.LockAttacks(true);
        skillManager.Player.PauseRegen(true);
        if (skillManager.Hotbar) skillManager.Hotbar.PauseCooldowns(true);
    }

    void PhaseIn(SkillManager skillManager)
    {
        if (!skillManager.Flag(WarpedKey)) return;
        skillManager.Set(WarpedKey, false);
        skillManager.SetInvincible(false);
        if (invisible && skillManager.Player.DebuffManager) skillManager.Player.DebuffManager.RemoveDebuff(invisible);
        skillManager.Player.LockAttacks(false);
        skillManager.Player.PauseRegen(false);
        if (skillManager.Hotbar) skillManager.Hotbar.PauseCooldowns(false);
    }
}
