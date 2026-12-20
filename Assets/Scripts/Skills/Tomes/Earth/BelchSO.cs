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
    [SerializeField] float distance = 2.5f, radius = 2.5f, streamLifetime = 1.2f;
    [SerializeField] DebuffData damageDown;

    const string AreaKey = "area";

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.GroundRumbles:
                Vector2 center = FrontOfSelf(sm, distance);
                sm.Set(AreaKey, center);
                SpawnVisual(sm, sandRockStream, center, AimAngle(sm), streamLifetime);
                break;
            case SkillEvents.StreamBurstsOut:
                Vector2 area = sm.Get(AreaKey, FrontOfSelf(sm, distance));
                var targets = Targets.Circle(area, radius, sm.transform);
                Hit(sm, targets, HitData(0), area);
                Apply(targets, damageDown);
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
