using UnityEngine;

/// <summary>
/// Synthesize (Nature, Magic, Support): summon a forest spirit that fights nearby enemies and heals you when you're close.
/// Its hits scale with your stats (they go through your damage formula).
/// Damage Stagger Pairs: [0] spirit hit (damage Low, stagger Low).
/// Clip SynthesizeCast: SpiritSummoned, Recovery. Spirit clips: SpiritAttack (SpiritStrikes), SpiritHeal (HealPulse);
/// without art the spirit attacks and heals on timers.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Nature/Synthesize")]
public class SynthesizeSO : SkillTomeSO
{
    [SerializeField] GameObject forestSpirit;
    [SerializeField] string attackClip = "SpiritAttack", healClip = "SpiritHeal";
    [SerializeField] float duration = 15f, moveSpeed = 4f, aggroRange = 7f, attackRange = 1.5f, attackInterval = 1.2f;
    [SerializeField] float healInterval = 3f, healRadius = 3f, followDistance = 1.5f;
    [SerializeField] int healAmount = 8;

    const string NextAttackKey = "nextAttack", NextHealKey = "nextHeal";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.SpiritSummoned:
                SkillObject old = FindObject(skillManager, "spirit");
                if (old) old.Release();
                SkillObject spirit = SpawnObject(skillManager, forestSpirit, skillManager.Position + Vector2.right, 0, duration);
                spirit.IsSummon = true;   // its hits use the Summon Damage Bonus stat
                spirit.Kind = "spirit";
                spirit.Set(NextAttackKey, Time.time + attackInterval);
                spirit.Set(NextHealKey, Time.time + healInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void UpdateObject(SkillObject spirit)
    {
        SkillManager skillManager = spirit.Caster;
        if (!skillManager || spirit.Kind != "spirit") return;

        // Pick the nearest enemy near the player; otherwise follow the player.
        if (!spirit.Target || Vector2.Distance(spirit.Target.transform.position, skillManager.Position) > aggroRange)
        {
            var nearest = Targets.Nearest(skillManager.Position, 1, aggroRange, skillManager.transform);
            spirit.Target = nearest.Count > 0 ? nearest[0] : null;
        }

        Vector2 goal = spirit.Target ? (Vector2)spirit.Target.transform.position : skillManager.Position;
        float stopAt = spirit.Target ? attackRange * 0.8f : followDistance;
        Vector2 toGoal = goal - spirit.Position;
        if (toGoal.magnitude > stopAt) spirit.transform.position += (Vector3)(toGoal.normalized * moveSpeed * Time.deltaTime);

        if (spirit.Target && toGoal.magnitude <= attackRange && Time.time >= spirit.Get(NextAttackKey, 0f))
        {
            spirit.Set(NextAttackKey, Time.time + attackInterval);
            PlayOrRun(spirit, attackClip, SkillEvents.SpiritStrikes);
        }
        if (Time.time >= spirit.Get(NextHealKey, 0f))
        {
            spirit.Set(NextHealKey, Time.time + healInterval);
            PlayOrRun(spirit, healClip, SkillEvents.HealPulse);
        }
    }

    public override void HandleObjectEvent(SkillObject spirit, string eventName)
    {
        if (spirit is null) throw new System.ArgumentNullException(nameof(spirit));
        switch (eventName)
        {
            case SkillEvents.SpiritStrikes:
                if (spirit.Target) Hit(spirit, spirit.Target, HitData(0));
                break;
            case SkillEvents.HealPulse:
                if (spirit.Caster && Vector2.Distance(spirit.Caster.Position, spirit.Position) <= healRadius) HealSelf(spirit.Caster, healAmount);
                break;
            default:
                base.HandleObjectEvent(spirit, eventName);
                break;
        }
    }
}
