using UnityEngine;

/// <summary>
/// Bubble (Water, Magic, Ranged): a bubble that pops on the first enemy it touches, Dampening it. Burned and
/// Electrocuted stacks on that enemy are doused: removed, each adding extra damage.
/// Damage Stagger Pairs: [0] pop (damage Med, stagger High, status Dampened), [1] douse (damage per stack removed).
/// Clip BubbleCast: BubbleLaunched, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Bubble")]
public class BubbleSO : SkillTomeSO
{
    [SerializeField] GameObject waterBubble;
    [SerializeField] float speed = 7f, range = 10f, radius = 0.7f;
    [SerializeField] Debuff burned, electrocuted;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.BubbleLaunched:
                Fire(sm, waterBubble, sm.AimDirection, speed, range, radius: radius);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject bubble, Collider2D enemy)
    {
        int stacks = 0;
        if (enemy.TryGetComponent(out DebuffManager dm))
        {
            stacks = dm.GetStackCount(burned) + dm.GetStackCount(electrocuted);
            dm.RemoveDebuff(burned);
            dm.RemoveDebuff(electrocuted);
        }
        AttackBaseData pop = HitData(0);
        AttackBaseData douse = HitData(1);
        // Copy with the douse damage added; tome data unchanged.
        Hit(bubble, enemy, new AttackBaseData(pop.Damage + douse.Damage * stacks, pop.Stagger, pop.Knockback, pop.DebuffData));
    }
}
