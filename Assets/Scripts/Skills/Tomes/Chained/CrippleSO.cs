using UnityEngine;

/// <summary>
/// Cripple (Chained, Physical, Melee): a blindingly fast kick at the nearest enemy; it can't heal for 45 seconds.
/// Damage Stagger Pairs: [0] hit (damage High, stagger High, debuff Crippled: strength 1, duration 45).
/// Clip CrippleCast: KickLands, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Cripple")]
public class CrippleSO : SkillTomeSO
{
    [SerializeField] float range = 2f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.KickLands:
                Hit(sm, Targets.Nearest(sm.Position, 1, range, sm.transform), HitData(0));
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }
}
