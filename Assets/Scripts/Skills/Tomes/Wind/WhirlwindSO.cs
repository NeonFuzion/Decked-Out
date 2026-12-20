using UnityEngine;

/// <summary>
/// Whirlwind (Wind, Magic, Ranged): a tornado in front of you that pulls enemies in, slows and damages them.
/// Standing inside it gives a small damage buff.
/// Damage Stagger Pairs: [0] tick (damage Low, stagger Med, debuff Slowed).
/// Clip WhirlwindCast: TornadoForms, Recovery. Tornado: Tick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Whirlwind")]
public class WhirlwindSO : SkillTomeSO
{
    [SerializeField] GameObject tornado;
    [SerializeField] float distance = 3f, radius = 2f, pullRadius = 4.5f, pullForce = 4f, duration = 4f, tickInterval = 0.4f;
    [SerializeField] float damageBuff = 0.1f;
    [SerializeField] bool timerTicks = true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.TornadoForms:
                SkillObject t = SpawnObject(sm, tornado, FrontOfSelf(sm, distance), 0, duration);
                t.Kind = "tornado";
                t.Radius = radius;
                if (timerTicks) t.Repeat(SkillEvents.Tick, tickInterval);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject t, string eventName)
    {
        if (t is null) throw new System.ArgumentNullException(nameof(t));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(t, eventName); return; }
        SkillManager sm = t.Caster;
        if (!sm) return;

        Pull(Targets.Circle(t.Position, pullRadius, sm.transform), t.Position, pullForce);
        Hit(t, t.TargetsInside(), HitData(0));
        if (Vector2.Distance(sm.Position, t.Position) <= radius) Buff(sm, PlayerStat.DamageBonus, damageBuff, tickInterval);
    }
}
