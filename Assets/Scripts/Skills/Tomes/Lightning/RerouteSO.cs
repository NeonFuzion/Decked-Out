using UnityEngine;

/// <summary>
/// Reroute (Lightning, Magic, Support): gives you the Reroute buff for a short window. While it's up you can move and
/// fight as normal, and incoming Magic damage is absorbed (you still take 20%, or 60% from bosses). When the buff ends,
/// or you press the skill again, 1.3x the absorbed damage is released as a shockwave around you.
/// Damage Stagger Pairs: [0] release (damage unused: it is the absorbed amount; stagger High).
/// Clips: RerouteCast (ChargeUp). The old RerouteLoop / RerouteRelease clips are no longer used.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Reroute")]
public class RerouteSO : SkillTomeSO
{
    [Tooltip("Optional: a visual that follows you while the buff is up.")]
    [SerializeField] GameObject buffEffect;
    [SerializeField] GameObject shockwaveEffect;
    [SerializeField] float window = 2.5f, radius = 4f, releaseMultiplier = 1.3f;
    [Range(0, 1)] [SerializeField] float keptFromNormal = 0.2f, keptFromBoss = 0.6f;

    const string Kind = "reroute", AbsorbedKey = "absorbed";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.ChargeUp:
                StartBuff(skillManager);
                skillManager.EndSkill();   // the buff carries on; you're free to act
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    void StartBuff(SkillManager skillManager)
    {
        SkillObject old = FindObject(skillManager, Kind);
        if (old) old.Release();

        SkillObject buff = SpawnObject(skillManager, buffEffect, skillManager.Position, 0, window);
        buff.Kind = Kind;
        buff.FollowCaster = true;
        buff.IsVisualOnly = true;
        buff.Set(AbsorbedKey, 0);
        ShowBuff(skillManager, window);

        SkillManager.IncomingHitRule absorb = (ref AttackData hit) =>
        {
            if (hit.AttackType != AttackType.Magic || buff.IsReleased) return true;
            bool boss = hit.Attacker && hit.Attacker.TryGetComponent(out Enemy enemy) && enemy.IsBoss;
            buff.Set(AbsorbedKey, buff.Get(AbsorbedKey, 0) + hit.Damage);
            hit = hit.WithDamage(Mathf.RoundToInt(hit.Damage * (boss ? keptFromBoss : keptFromNormal)));
            return true;
        };
        skillManager.AddIncomingHitRule(absorb);

        buff.Released += _ =>
        {
            skillManager.RemoveIncomingHitRule(absorb);
            ClearBuff(skillManager);
            Release(skillManager, buff.Get(AbsorbedKey, 0));
        };
    }

    void Release(SkillManager skillManager, int absorbed)
    {
        if (!skillManager) return;
        SpawnVisual(skillManager, shockwaveEffect, skillManager.Position, 0, 0.6f);
        int damage = Mathf.RoundToInt(absorbed * releaseMultiplier);
        AttackBaseData release = HitData(0);
        if (damage > 0) Hit(skillManager, Targets.Circle(skillManager.Position, radius, skillManager.transform), new AttackBaseData(damage, release.Stagger, release.Knockback, release.DebuffData));
    }

    /// <summary>Pressing the skill while the buff is up releases it early (even while the skill is on cooldown).</summary>
    public override bool HandleExtraInput(SkillManager skillManager, int slot)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject buff = FindObject(skillManager, Kind);
        if (!buff || buff.IsReleased) return false;
        buff.Release();
        return true;
    }
}
