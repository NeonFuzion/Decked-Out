using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Fracture (Haunted, Magic, Ranged): a long, randomly branching line that ticks fast on enemies touching it, with
/// lifesteal; every tick lowers their magic defense a little (stacking).
/// Damage Stagger Pairs: [0] tick (damage Med, stagger High). Magic defense down is the debuff below (stacking asset).
/// Clip FractureCast: LineSplitsOut, Recovery. Line: Tick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Fracture")]
public class FractureSO : SkillTomeSO
{
    [SerializeField] GameObject fractureLine;
    [SerializeField] float length = 10f, width = 0.8f, duration = 2f, tickInterval = 0.2f, lifesteal = 0.2f;
    [SerializeField] int branches = 3;
    [SerializeField] float branchAngle = 40f, branchLengthShare = 0.5f;
    [SerializeField] DebuffData magicDefenseDown;
    [SerializeField] bool timerTicks = true;

    const string SegmentsKey = "segments";

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.LineSplitsOut:
                SkillObject line = SpawnObject(sm, fractureLine, sm.Position, AimAngle(sm), duration);
                line.Kind = "line";
                line.Set(SegmentsKey, BuildSegments(sm.Position, sm.AimDirection));
                if (timerTicks) line.Repeat(SkillEvents.Tick, tickInterval);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    /// <summary>The main line plus random branches: (start, direction, length) each.</summary>
    List<(Vector2 start, Vector2 dir, float length)> BuildSegments(Vector2 origin, Vector2 direction)
    {
        List<(Vector2, Vector2, float)> segments = new () { (origin, direction, length) };
        for (int i = 0; i < branches; i++)
        {
            float along = Random.Range(0.2f, 0.8f) * length;
            float angle = Random.Range(-branchAngle, branchAngle);
            Vector2 dir = Quaternion.Euler(0, 0, angle) * direction;
            segments.Add((origin + direction * along, dir, length * branchLengthShare));
        }
        return segments;
    }

    public override void HandleObjectEvent(SkillObject line, string eventName)
    {
        if (line is null) throw new System.ArgumentNullException(nameof(line));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(line, eventName); return; }
        SkillManager sm = line.Caster;
        if (!sm) return;

        HashSet<Collider2D> touched = new ();
        foreach (var (start, dir, len) in line.Get<List<(Vector2, Vector2, float)>>(SegmentsKey) ?? new List<(Vector2, Vector2, float)>())
            touched.UnionWith(Targets.Line(start, dir, len, width, sm.transform));

        Hit(line, touched, HitData(0));
        Lifesteal(sm, lifesteal);
        Apply(touched, magicDefenseDown);
    }
}
