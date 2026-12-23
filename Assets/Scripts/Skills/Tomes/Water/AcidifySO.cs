using UnityEngine;

/// <summary>
/// Acidify (Water, Magic, Melee): a burst of polluted water around you, Poisoning and Weakening targets.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Med, status Poisoned). Weakened is the extra debuff below.
/// Clip AcidifyCast: Burst, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Acidify")]
public class AcidifySO : SkillTomeSO
{
    [SerializeField] GameObject burstEffect;
    [SerializeField] float radius = 2.5f;
    [SerializeField] DebuffData weakened;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.Burst:
                SpawnVisual(skillManager, burstEffect, skillManager.Position, 0, 0.6f);
                var targets = Targets.Circle(skillManager.Position, radius, skillManager.transform);
                Hit(skillManager, targets, HitData(0));
                Apply(targets, weakened);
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
