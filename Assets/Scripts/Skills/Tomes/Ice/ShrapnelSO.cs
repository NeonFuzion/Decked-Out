using UnityEngine;

/// <summary>
/// Shrapnel (Ice, Physical, Ranged): raise an ice wall that blocks attacks from the front, then shatter it into shards.
/// Damage Stagger Pairs: [0] shard (damage Med, stagger High).
/// Clip ShrapnelCast: WallRises, WallShatters, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Shrapnel")]
public class ShrapnelSO : SkillTomeSO
{
    [SerializeField] GameObject iceWall, iceShard;
    [SerializeField] int shardCount = 9;
    [SerializeField] float spreadAngle = 100f, shardSpeed = 14f, shardRange = 9f, wallDistance = 1.2f;
    [Tooltip("Upgrade A: blocking an attack within the parry window after the wall rises boosts the shards.")]
    [SerializeField] bool upgradeA;
    [SerializeField] float parryWindow = 0.4f, parryDamageBonus = 1.5f;

    const string WallKey = "wall", ParriedKey = "parried", WallTimeKey = "wallTime", ShardHitKey = "hit";

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.WallRises:
                SkillObject wall = SpawnObject(skillManager, iceWall, FrontOfSelf(skillManager, wallDistance), AimAngle(skillManager));
                wall.Kind = "wall";
                skillManager.Set(WallKey, wall);
                skillManager.Set(WallTimeKey, Time.time);
                break;

            case SkillEvents.WallShatters:
                BreakWall(skillManager);
                AttackBaseData shard = skillManager.Flag(ParriedKey) ? HitData(0).Scaled(parryDamageBonus) : HitData(0);
                for (int i = 0; i < shardCount; i++)
                {
                    float spread = shardCount == 1 ? 0.5f : i / (float)(shardCount - 1);
                    Vector2 direction = Quaternion.Euler(0, 0, Mathf.Lerp(-spreadAngle / 2, spreadAngle / 2, spread)) * skillManager.AimDirection;
                    SkillObject shardObject = Fire(skillManager, iceShard, direction, shardSpeed, shardRange, from: FrontOfSelf(skillManager, wallDistance));
                    shardObject.Kind = "shard";
                    shardObject.Set(ShardHitKey, shard);   // the copy carried by the shard; tome data unchanged
                }
                break;

            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;

            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    /// <summary>While the wall stands, hits coming from in front of the player are blocked.</summary>
    public override bool ModifyIncoming(SkillManager skillManager, ref AttackData hit)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject wall = skillManager.Get<SkillObject>(WallKey);
        if (!wall || wall.IsReleased) return true;
        Vector2 toAttack = hit.Origin - skillManager.Position;
        if (Vector2.Dot(toAttack, skillManager.AimDirection) <= 0) return true;

        if (upgradeA && Time.time - skillManager.Get(WallTimeKey, 0f) <= parryWindow) skillManager.Set(ParriedKey, true);
        return false;
    }

    public override void OnObjectHit(SkillObject skillObject, Collider2D enemy)
    {
        if (skillObject is null) throw new System.ArgumentNullException(nameof(skillObject));
        if (skillObject.Kind == "shard") Hit(skillObject, enemy, skillObject.Get(ShardHitKey, HitData(0)));
    }

    public override void OnCastEnded(SkillManager skillManager) => BreakWall(skillManager);

    void BreakWall(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject wall = skillManager.Get<SkillObject>(WallKey);
        if (wall) wall.Release();
        skillManager.Remove(WallKey);
    }
}
