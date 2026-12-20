using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quicksand (Earth, Magic, Ranged): a zone around you that slows enemies and deals steady tick damage.
/// Damage Stagger Pairs: [0] tick (damage Low, stagger Low, debuff Slowed), [1] upgrade A tick (damage Med, debuff Immobilized).
/// Clip QuicksandCast: SandSpreads, Recovery. Zone: Tick every tickInterval (or from its own clip if timerTicks is off).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Quicksand")]
public class QuicksandSO : SkillTomeSO
{
    [SerializeField] GameObject quicksand;
    [SerializeField] float radius = 3.5f, duration = 5f, tickInterval = 0.5f;
    [Tooltip("Send Tick on a timer. Turn off if the zone's own clip sends Tick.")]
    [SerializeField] bool timerTicks = true;
    [Tooltip("Upgrade A: a short cone in front of you that immobilizes and hits harder (Damage Stagger Pairs[1]).")]
    [SerializeField] bool upgradeA;
    [SerializeField] float coneRange = 3f, coneAngle = 70f;
    [Tooltip("Upgrade B: move faster while the zone lasts.")]
    [SerializeField] bool upgradeB;
    [SerializeField] float moveSpeedBonus = 0.3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.SandSpreads:
                SkillObject zone = SpawnObject(sm, quicksand, upgradeA ? FrontOfSelf(sm, coneRange / 2) : sm.Position, AimAngle(sm), duration);
                zone.Kind = "zone";
                zone.Radius = radius;
                zone.Set("origin", sm.Position);
                zone.Set("direction", sm.AimDirection);
                if (timerTicks) zone.Repeat(SkillEvents.Tick, tickInterval);
                if (upgradeB)
                {
                    StatBoost speed = BuffWhile(sm, PlayerStat.MoveSpeed, moveSpeedBonus);
                    zone.Released += _ => RemoveBuff(sm, speed);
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

    public override void HandleObjectEvent(SkillObject zone, string eventName)
    {
        if (zone is null) throw new System.ArgumentNullException(nameof(zone));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(zone, eventName); return; }

        List<Collider2D> inside = upgradeA
            ? Targets.Cone(zone.Get("origin", zone.Position), zone.Get("direction", Vector2.right), coneRange, coneAngle, zone.Caster ? zone.Caster.transform : null)
            : zone.TargetsInside();
        Hit(zone, inside, HitData(upgradeA ? 1 : 0));
    }
}
