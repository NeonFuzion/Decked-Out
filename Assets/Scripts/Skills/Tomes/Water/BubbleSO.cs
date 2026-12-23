using UnityEngine;

/// <summary>
/// Bubble (Water, Magic, Ranged): a bubble that pops on the first enemy it touches, Dampening it. Burned and
/// Electrocuted stacks on that enemy are doused: removed, each adding extra damage.
/// Disruption Attack: the douse damage scales with Disruption Affinity.
/// Damage Stagger Pairs: [0] pop (damage Med, stagger High, status Dampened), [1] douse (damage per stack removed).
/// Clip BubbleCast: BubbleLaunched, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Bubble")]
public class BubbleSO : DisruptionAttackSO
{
    [SerializeField] GameObject waterBubble;
    [SerializeField] float speed = 7f, range = 10f, radius = 0.7f;
    [SerializeField] Debuff burned, electrocuted;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.BubbleLaunched:
                Fire(skillManager, waterBubble, skillManager.AimDirection, speed, range, radius: radius);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject bubble, Collider2D enemy)
    {
        int stacks = 0;
        if (enemy.TryGetComponent(out DebuffManager debuffs))
        {
            stacks = debuffs.GetStackCount(burned) + debuffs.GetStackCount(electrocuted);
            debuffs.RemoveDebuff(burned);
            debuffs.RemoveDebuff(electrocuted);
        }
        AttackBaseData pop = HitData(0);
        AttackBaseData douse = HitData(1);
        // Copy with the douse damage added; tome data unchanged.
        int douseDamage = bubble.Caster ? Disrupt(bubble.Caster, douse.Damage * stacks) : douse.Damage * stacks;
        Hit(bubble, enemy, new AttackBaseData(pop.Damage + douseDamage, pop.Stagger, pop.Knockback, pop.DebuffData));
    }
}
