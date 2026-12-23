using UnityEngine;

/// <summary>
/// Frostbite (Ice, Magic, Ranged): strike the aimed enemy with frost. Its defense-down debuffs become a burn.
/// Disruption Attack: the converted burn's damage scales with Disruption Affinity.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Low).
/// Clip FrostbiteCast: FrostStrikes, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Frostbite")]
public class FrostbiteSO : DisruptionAttackSO
{
    [Tooltip("Debuffs that count as defense-down: assign Weakened and the MagicDefenseDown asset.")]
    [SerializeField] Debuff[] defenseDownDebuffs;
    [SerializeField] Debuff burned;
    [Tooltip("Burn damage per tick for each 1.0 of the converted debuff's strength.")]
    [SerializeField] float burnDamagePerStrength = 20f;
    [SerializeField] float minimumBurnDuration = 2f;
    [SerializeField] GameObject frostEffect;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.FrostStrikes:
                Collider2D target = AimTarget(skillManager);
                if (!target) break;
                SpawnVisual(skillManager, frostEffect, target.transform.position);
                Hit(skillManager, target, HitData(0));
                ConvertToBurn(skillManager, target);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    void ConvertToBurn(SkillManager skillManager, Collider2D target)
    {
        float damagePerStrength = Disrupt(skillManager, burnDamagePerStrength);
        if (!burned || defenseDownDebuffs == null || !target.TryGetComponent(out DebuffManager manager)) return;
        foreach (Debuff debuff in defenseDownDebuffs)
        {
            if (!debuff || !manager.HasDebuff(debuff)) continue;
            var stacks = manager.GetStacks(debuff);
            manager.RemoveDebuff(debuff);
            foreach (var (strength, remaining) in stacks)
                // Potency is already in the damage (reaction), so the burn itself isn't amplified a second time.
                manager.InflictDebuff(burned, Mathf.Max(remaining, minimumBurnDuration), strength * damagePerStrength);
        }
    }
}
