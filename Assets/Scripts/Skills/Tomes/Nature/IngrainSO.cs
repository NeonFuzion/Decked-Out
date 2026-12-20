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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.RootsDigIn:
                sm.OverrideMovement(true);
                sm.Set(BuffKey, BuffWhile(sm, PlayerStat.Defense, defenseBonus));
                sm.Set(EndKey, Time.time + duration);
                sm.Play(loopClip);
                break;
            case SkillEvents.HealTick:
                HealSelf(sm, healPerTick);
                if (Time.time >= sm.Get(EndKey, 0f)) sm.Play(endClip);
                break;
            case SkillEvents.RootsPullOut:
                RemoveDefense(sm);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnCastEnded(SkillManager sm) => RemoveDefense(sm);

    void RemoveDefense(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        RemoveBuff(sm, sm.Get<StatBoost>(BuffKey));
        sm.Remove(BuffKey);
    }
}
