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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.LineSplitsOut:
                SkillObject line = SpawnObject(skillManager, fractureLine, skillManager.Position, AimAngle(skillManager), duration);
                line.IsSummon = true;   // its hits use the Summon Damage Bonus stat
                line.Kind = "line";
                line.Set(SegmentsKey, BuildSegments(skillManager.Position, skillManager.AimDirection));
                if (timerTicks) line.Repeat(SkillEvents.Tick, tickInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    /// <summary>The main line plus random branches: (start, direction, length) each.</summary>
    List<(Vector2 start, Vector2 segmentDirection, float length)> BuildSegments(Vector2 origin, Vector2 direction)
    {
        List<(Vector2, Vector2, float)> segments = new () { (origin, direction, length) };
        for (int i = 0; i < branches; i++)
        {
            float along = Random.Range(0.2f, 0.8f) * length;
            float angle = Random.Range(-branchAngle, branchAngle);
            Vector2 segmentDirection = Quaternion.Euler(0, 0, angle) * direction;
            segments.Add((origin + direction * along, segmentDirection, length * branchLengthShare));
        }
        return segments;
    }

    public override void HandleObjectEvent(SkillObject line, string eventName)
    {
        if (line is null) throw new System.ArgumentNullException(nameof(line));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(line, eventName); return; }
        SkillManager skillManager = line.Caster;
        if (!skillManager) return;

        HashSet<Collider2D> touched = new ();
        foreach (var (start, segmentDirection, len) in line.Get<List<(Vector2, Vector2, float)>>(SegmentsKey) ?? new List<(Vector2, Vector2, float)>())
            touched.UnionWith(Targets.Line(start, segmentDirection, len, width, skillManager.transform));

        Hit(line, touched, HitData(0));
        Lifesteal(skillManager, lifesteal);
        Apply(touched, magicDefenseDown);
    }
}
