using UnityEngine;

/// <summary>
/// Frostbite (Ice, Magic, Ranged): strike the aimed enemy with frost. Its defense-down debuffs become a burn.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Low).
/// Clip FrostbiteCast: FrostStrikes, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Frostbite")]
public class FrostbiteSO : SkillTomeSO
{
    [Tooltip("Debuffs that count as defense-down: assign Weakened and the MagicDefenseDown asset.")]
    [SerializeField] Debuff[] defenseDownDebuffs;
    [SerializeField] Debuff burned;
    [Tooltip("Burn damage per tick for each 1.0 of the converted debuff's strength.")]
    [SerializeField] float burnDamagePerStrength = 20f;
    [SerializeField] float minimumBurnDuration = 2f;
    [SerializeField] GameObject frostEffect;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.FrostStrikes:
                Collider2D target = AimTarget(sm);
                if (!target) break;
                SpawnVisual(sm, frostEffect, target.transform.position);
                Hit(sm, target, HitData(0));
                ConvertToBurn(target);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    void ConvertToBurn(Collider2D target)
    {
        if (!burned || defenseDownDebuffs == null || !target.TryGetComponent(out DebuffManager manager)) return;
        foreach (Debuff debuff in defenseDownDebuffs)
        {
            if (!debuff || !manager.HasDebuff(debuff)) continue;
            var stacks = manager.GetStacks(debuff);
            manager.RemoveDebuff(debuff);
            foreach (var (strength, remaining) in stacks)
                manager.InflictDebuff(burned, Mathf.Max(remaining, minimumBurnDuration), strength * burnDamagePerStrength);
        }
    }
}
