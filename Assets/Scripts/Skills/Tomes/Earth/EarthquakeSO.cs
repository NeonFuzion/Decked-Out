using UnityEngine;

/// <summary>
/// Earthquake (Earth, Magic, Ranged): a fissure in front of you that damages enemies in a line.
/// Disruption Attack: Slowed enemies can't keep their footing and take bonus damage and stagger.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High).
/// Clip EarthquakeCast: FissureOpens, FissureErupts, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Earthquake")]
public class EarthquakeSO : DisruptionAttackSO
{
    [SerializeField] GameObject fissure;
    [SerializeField] Debuff slowed;
    [Tooltip("Bonus damage and stagger against Slowed enemies (0.5 = +50%), scaled by Disruption Affinity.")]
    [SerializeField] float toppleBonus = 0.5f;
    [SerializeField] float length = 6f, width = 1.5f, fissureLifetime = 1.5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.FissureOpens:
                skillManager.Set("origin", skillManager.Position);
                skillManager.Set("direction", skillManager.AimDirection);
                SpawnVisual(skillManager, fissure, skillManager.Position + skillManager.AimDirection * (length / 2), AimAngle(skillManager), fissureLifetime);
                break;
            case SkillEvents.FissureErupts:
                foreach (Collider2D target in Targets.Line(skillManager.Get("origin", skillManager.Position), skillManager.Get("direction", skillManager.AimDirection), length, width, skillManager.transform))
                    Hit(skillManager, target, WithReaction(skillManager, HitData(0), Has(target, slowed) ? toppleBonus : 0, staggerToo: true));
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
