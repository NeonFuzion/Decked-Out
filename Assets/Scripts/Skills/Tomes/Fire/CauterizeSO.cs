using UnityEngine;

/// <summary>
/// Cauterize (Fire, Physical, Melee): stab the closest enemies with a blade of fire. More current Mana = more damage.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger High, status Burned 30s).
/// Clip CauterizeCast: Stab, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Cauterize")]
public class CauterizeSO : SkillTomeSO
{
    [SerializeField] int targetCount = 3;
    [SerializeField] float range = 2.5f;
    [Tooltip("Damage multiplier at full Mana (scales linearly from 1 at empty).")]
    [SerializeField] float fullManaMultiplier = 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        switch (eventName)
        {
            case SkillEvents.Stab:
                float manaShare = sm.Player.MaxMana > 0 ? sm.Player.CurrentMana / sm.Player.MaxMana : 0;
                float multiplier = Mathf.Lerp(1, fullManaMultiplier, manaShare);
                Hit(sm, Targets.Nearest(sm.Position, targetCount, range, sm.transform), HitData(0).Scaled(multiplier));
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
