using UnityEngine;

/// <summary>
/// Belch (Earth, Physical, Ranged): a stream of sand and rocks bursts from the ground in front of you,
/// slowing enemies hit and lowering their damage.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Low, debuff Slowed). DamageDown is the extra debuff below.
/// Clip BelchCast: GroundRumbles, StreamBurstsOut, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Belch")]
public class BelchSO : SkillTomeSO
{
    [SerializeField] GameObject sandRockStream;
    [SerializeField] float distance = 3.2f, radius = 3.5f, streamLifetime = 1.2f;
    [SerializeField] DebuffData damageDown;

    const string AreaKey = "area";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.GroundRumbles:
                Vector2 center = FrontOfSelf(skillManager, distance);
                skillManager.Set(AreaKey, center);
                SpawnVisual(skillManager, sandRockStream, center, AimAngle(skillManager), streamLifetime);
                break;
            case SkillEvents.StreamBurstsOut:
                Vector2 area = skillManager.Get(AreaKey, FrontOfSelf(skillManager, distance));
                var targets = Targets.Circle(area, radius, skillManager.transform);
                Hit(skillManager, targets, HitData(0), area);
                Apply(targets, damageDown);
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
