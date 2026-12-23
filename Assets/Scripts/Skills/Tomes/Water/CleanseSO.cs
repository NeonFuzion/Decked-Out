using UnityEngine;

/// <summary>
/// Cleanse (Water, Magic, Support): a stationary raincloud that slowly heals you and removes your debuffs while you stay near it.
/// Clip CleanseCast: CloudForms, Recovery. Cloud: RainTick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Cleanse")]
public class CleanseSO : SkillTomeSO
{
    [SerializeField] GameObject rainCloud;
    [SerializeField] float duration = 8f, radius = 3f, tickInterval = 1f;
    [SerializeField] int healPerTick = 6;
    [SerializeField] bool timerTicks = true;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.CloudForms:
                SkillObject old = FindObject(skillManager, "cloud");
                if (old) old.Release();
                SkillObject cloud = SpawnObject(skillManager, rainCloud, skillManager.Position, 0, duration);
                cloud.Kind = "cloud";
                cloud.Radius = radius;
                if (timerTicks) cloud.Repeat(SkillEvents.RainTick, tickInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject cloud, string eventName)
    {
        if (cloud is null) throw new System.ArgumentNullException(nameof(cloud));
        if (eventName != SkillEvents.RainTick) { base.HandleObjectEvent(cloud, eventName); return; }
        SkillManager skillManager = cloud.Caster;
        if (!skillManager || Vector2.Distance(skillManager.Position, cloud.Position) > radius) return;
        HealSelf(skillManager, healPerTick);
        if (skillManager.Player.DebuffManager) skillManager.Player.DebuffManager.ClearDebuffs();
    }
}
