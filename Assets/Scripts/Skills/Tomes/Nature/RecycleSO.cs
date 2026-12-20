using UnityEngine;

/// <summary>
/// Recycle (Nature, Magic, Support): spend half of your current Mana to cut every skill's remaining cooldown in half.
/// Leave Resource Cost at 0 on the asset: the cost is taken here, as a share of current Mana.
/// Clip RecycleCast: EnergyReturned, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Recycle")]
public class RecycleSO : SkillTomeSO
{
    [Range(0, 1)] [SerializeField] float manaShare = 0.5f, cooldownReduction = 0.5f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.EnergyReturned:
                sm.Player.ConsumeResource(CombatResource.Mana, sm.Player.CurrentMana * manaShare);
                ReduceCooldowns(sm, cooldownReduction);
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
