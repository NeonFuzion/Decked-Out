using UnityEngine;

/// <summary>
/// Ingrain (Nature, Physical, Support): root yourself, healing quickly with a large defense buff, unable to move.
/// Clips: IngrainCast (RootsDigIn), IngrainLoop (HealTick, looping), IngrainEnd (RootsPullOut, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Ingrain")]
public class IngrainSO : SkillTomeSO
{
    [SerializeField] string loopClip = "IngrainLoop", endClip = "IngrainEnd";
    [SerializeField] float duration = 4f, defenseBonus = 1.5f;
    [SerializeField] int healPerTick = 6;

    const string EndKey = "endTime", BuffKey = "defense";

    public override float MaxCastTime => duration + 3f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.RootsDigIn:
                skillManager.OverrideMovement(true);
                skillManager.Set(BuffKey, BuffWhile(skillManager, skillManager.Player.Stats.Defense, defenseBonus));
                skillManager.Set(EndKey, Time.time + duration);
                skillManager.Play(loopClip);
                break;
            case SkillEvents.HealTick:
                HealSelf(skillManager, healPerTick);
                if (Time.time >= skillManager.Get(EndKey, 0f)) skillManager.Play(endClip);
                break;
            case SkillEvents.RootsPullOut:
                RemoveDefense(skillManager);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager skillManager) => RemoveDefense(skillManager);

    void RemoveDefense(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        RemoveBuff(skillManager, skillManager.Get<StatBoost>(BuffKey));
        skillManager.Remove(BuffKey);
    }
}
