using UnityEngine;

/// <summary>
/// Reroute (Lightning, Magic, Support): for a short window, absorb incoming Magic damage (you still take 20%, or 60%
/// from bosses). Recast, or wait for the window to end, to release 1.3x the absorbed damage as a shockwave.
/// Damage Stagger Pairs: [0] release (damage unused: it is the absorbed amount; stagger High).
/// Clips: RerouteCast (ChargeUp), RerouteLoop (HoldingCharge, looping), RerouteRelease (Shockwave, Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Reroute")]
public class RerouteSO : SkillTomeSO
{
    [SerializeField] string loopClip = "RerouteLoop", releaseClip = "RerouteRelease";
    [SerializeField] GameObject shockwaveEffect;
    [SerializeField] float window = 2.5f, radius = 4f, releaseMultiplier = 1.3f;
    [Range(0, 1)] [SerializeField] float keptFromNormal = 0.2f, keptFromBoss = 0.6f;

    const string AbsorbedKey = "absorbed", UntilKey = "absorbUntil", RecastKey = "recast";

    public override float MaxCastTime => window + 3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.ChargeUp:
                sm.Set(AbsorbedKey, 0);
                sm.Set(UntilKey, Time.time + window);
                sm.Play(loopClip);
                break;
            case SkillEvents.HoldingCharge:
                if (sm.Flag(RecastKey) || Time.time >= sm.Get(UntilKey, 0f)) sm.Play(releaseClip);   // window end releases too
                break;
            case SkillEvents.Shockwave:
                sm.Set(UntilKey, 0f);
                SpawnVisual(sm, shockwaveEffect, sm.Position, 0, 0.6f);
                int damage = Mathf.RoundToInt(sm.Get(AbsorbedKey, 0) * releaseMultiplier);
                AttackBaseData release = HitData(0);
                if (damage > 0) Hit(sm, Targets.Circle(sm.Position, radius, sm.transform), new AttackBaseData(damage, release.Stagger, release.Knockback, release.DebuffData));
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override bool ModifyIncoming(SkillManager sm, ref AttackData hit)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        if (hit.AttackType != AttackType.Magic || Time.time >= sm.Get(UntilKey, 0f)) return true;
        bool boss = hit.Attacker && hit.Attacker.TryGetComponent(out Enemy enemy) && enemy.IsBoss;
        sm.Set(AbsorbedKey, sm.Get(AbsorbedKey, 0) + hit.Damage);
        hit = hit.WithDamage(Mathf.RoundToInt(hit.Damage * (boss ? keptFromBoss : keptFromNormal)));
        return true;
    }

    public override void OnRecast(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.Set(RecastKey, true);
    }
}
