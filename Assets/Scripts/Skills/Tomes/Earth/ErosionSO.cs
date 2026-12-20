using UnityEngine;

/// <summary>
/// Erosion (Earth, Magic, Ranged): a slow, wide stream of sand that moves forward and Weakens enemies it covers.
/// Damage Stagger Pairs: [0] tick (damage Low, stagger Med, debuff Weakened).
/// Clip ErosionCast: StreamReleased, Recovery. Stream: Tick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Erosion")]
public class ErosionSO : SkillTomeSO
{
    [SerializeField] GameObject sandStream;
    [SerializeField] float width = 4f, depth = 2f, speed = 2f, duration = 4f, tickInterval = 0.5f;
    [SerializeField] bool timerTicks = true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.StreamReleased:
                SkillObject stream = SpawnObject(sm, sandStream, sm.Position, AimAngle(sm), duration);
                stream.Kind = "stream";
                stream.Direction = sm.AimDirection;
                stream.Speed = speed;
                stream.BoxSize = new Vector2(width, depth);
                if (timerTicks) stream.Repeat(SkillEvents.Tick, tickInterval);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject stream, string eventName)
    {
        if (stream is null) throw new System.ArgumentNullException(nameof(stream));
        if (eventName == SkillEvents.Tick) Hit(stream, stream.TargetsInside(), HitData(0));
        else base.HandleObjectEvent(stream, eventName);
    }
}
