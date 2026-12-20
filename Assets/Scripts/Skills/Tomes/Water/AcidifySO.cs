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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Burst:
                SpawnVisual(sm, burstEffect, sm.Position, 0, 0.6f);
                var targets = Targets.Circle(sm.Position, radius, sm.transform);
                Hit(sm, targets, HitData(0));
                Apply(targets, weakened);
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
