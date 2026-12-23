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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.EnergyReturned:
                skillManager.Player.ConsumeResource(CombatResource.Mana, skillManager.Player.CurrentMana * manaShare);
                ReduceCooldowns(skillManager, cooldownReduction);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }
}
