using UnityEngine;

/// <summary>
/// Cripple (Chained, Physical, Melee): a blindingly fast kick at the nearest enemy; it can't heal for 45 seconds.
/// Disruption Attack: ruptures wounds. Bleed stacks on the target are used up, each adding bonus damage.
/// Damage Stagger Pairs: [0] hit (damage High, stagger High, debuff Crippled: strength 1, duration 45).
/// Clip CrippleCast: KickLands, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Cripple")]
public class CrippleSO : DisruptionAttackSO
{
    [SerializeField] float range = 2f;
    [SerializeField] Debuff bleed;
    [Tooltip("Bonus damage per Bleed stack ruptured, scaled by Disruption Affinity.")]
    [SerializeField] int ruptureDamage = 12;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.KickLands:
                foreach (Collider2D target in Targets.Nearest(skillManager.Position, 1, range, skillManager.transform))
                {
                    AttackBaseData hit = HitData(0);
                    int stacks = Stacks(target, bleed);
                    if (stacks > 0)
                    {
                        StatusesOf(target).RemoveDebuff(bleed);
                        hit = new AttackBaseData(hit.Damage + Disrupt(skillManager, ruptureDamage * stacks), hit.Stagger, hit.Knockback, hit.DebuffData);
                    }
                    Hit(skillManager, target, hit);
                }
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
