using UnityEngine;

/// <summary>
/// Earthquake (Earth, Magic, Ranged): a fissure in front of you that damages enemies in a line.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High).
/// Clip EarthquakeCast: FissureOpens, FissureErupts, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Earthquake")]
public class EarthquakeSO : SkillTomeSO
{
    [SerializeField] GameObject fissure;
    [SerializeField] float length = 6f, width = 1.5f, fissureLifetime = 1.5f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.FissureOpens:
                sm.Set("origin", sm.Position);
                sm.Set("direction", sm.AimDirection);
                SpawnVisual(sm, fissure, sm.Position + sm.AimDirection * (length / 2), AimAngle(sm), fissureLifetime);
                break;
            case SkillEvents.FissureErupts:
                Hit(sm, Targets.Line(sm.Get("origin", sm.Position), sm.Get("direction", sm.AimDirection), length, width, sm.transform), HitData(0));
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
