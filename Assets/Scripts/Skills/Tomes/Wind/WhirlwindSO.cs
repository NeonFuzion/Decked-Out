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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.TornadoForms:
                SkillObject tornadoObject = SpawnObject(skillManager, tornado, FrontOfSelf(skillManager, distance), 0, duration);
                tornadoObject.IsSummon = true;   // its hits use the Summon Damage Bonus stat
                tornadoObject.Kind = "tornado";
                tornadoObject.Radius = radius;
                if (timerTicks) tornadoObject.Repeat(SkillEvents.Tick, tickInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject tornadoObject, string eventName)
    {
        if (tornadoObject is null) throw new System.ArgumentNullException(nameof(tornadoObject));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(tornadoObject, eventName); return; }
        SkillManager skillManager = tornadoObject.Caster;
        if (!skillManager) return;

        Pull(Targets.Circle(tornadoObject.Position, pullRadius, skillManager.transform), tornadoObject.Position, pullForce);
        Hit(tornadoObject, tornadoObject.TargetsInside(), HitData(0));
        if (Vector2.Distance(skillManager.Position, tornadoObject.Position) <= radius) Buff(skillManager, skillManager.Player.Stats.DamageBonus, damageBuff, tickInterval);
    }
}
