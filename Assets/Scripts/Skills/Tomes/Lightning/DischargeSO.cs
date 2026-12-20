using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Discharge (Lightning, Magic, Melee): a burst around you, stronger for each Electrocuted enemy nearby;
/// Electrocuted enemies hit are stunned briefly and lose the effect.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High).
/// Clip DischargeCast: Burst, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Discharge")]
public class DischargeSO : SkillTomeSO
{
    [SerializeField] GameObject burstEffect;
    [SerializeField] float radius = 3.5f, bonusPerCharged = 0.25f;
    [SerializeField] Debuff electrocuted;
    [SerializeField] DebuffData stun;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Burst:
                SpawnVisual(sm, burstEffect, sm.Position, 0, 0.6f);
                List<Collider2D> targets = Targets.Circle(sm.Position, radius, sm.transform);
                List<DebuffManager> charged = new ();
                foreach (Collider2D t in targets)
                    if (t.TryGetComponent(out DebuffManager manager) && manager.HasDebuff(electrocuted)) charged.Add(manager);

                Hit(sm, targets, HitData(0).Scaled(1 + bonusPerCharged * charged.Count));
                foreach (DebuffManager dm in charged)
                {
                    dm.RemoveDebuff(electrocuted);
                    if (stun.Debuff) dm.InflictDebuff(stun.Debuff, stun.Duration, stun.Strength);
                }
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
