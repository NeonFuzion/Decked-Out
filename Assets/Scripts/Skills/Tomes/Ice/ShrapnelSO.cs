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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.WallRises:
                SkillObject wall = SpawnObject(sm, iceWall, FrontOfSelf(sm, wallDistance), AimAngle(sm));
                wall.Kind = "wall";
                sm.Set(WallKey, wall);
                sm.Set(WallTimeKey, Time.time);
                break;

            case SkillEvents.WallShatters:
                BreakWall(sm);
                AttackBaseData shard = sm.Flag(ParriedKey) ? HitData(0).Scaled(parryDamageBonus) : HitData(0);
                for (int i = 0; i < shardCount; i++)
                {
                    float t = shardCount == 1 ? 0.5f : i / (float)(shardCount - 1);
                    Vector2 dir = Quaternion.Euler(0, 0, Mathf.Lerp(-spreadAngle / 2, spreadAngle / 2, t)) * sm.AimDirection;
                    SkillObject s = Fire(sm, iceShard, dir, shardSpeed, shardRange, from: FrontOfSelf(sm, wallDistance));
                    s.Kind = "shard";
                    s.Set(ShardHitKey, shard);   // the copy carried by the shard; tome data unchanged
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

    /// <summary>While the wall stands, hits coming from in front of the player are blocked.</summary>
    public override bool ModifyIncoming(SkillManager sm, ref AttackData hit)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        SkillObject wall = sm.Get<SkillObject>(WallKey);
        if (!wall || wall.IsReleased) return true;
        Vector2 toAttack = hit.Origin - sm.Position;
        if (Vector2.Dot(toAttack, sm.AimDirection) <= 0) return true;

        if (upgradeA && Time.time - sm.Get(WallTimeKey, 0f) <= parryWindow) sm.Set(ParriedKey, true);
        return false;
    }

    public override void OnObjectHit(SkillObject obj, Collider2D enemy)
    {
        if (obj is null) throw new System.ArgumentNullException(nameof(obj));
        if (obj.Kind == "shard") Hit(obj, enemy, obj.Get(ShardHitKey, HitData(0)));
    }

    public override void OnCastEnded(SkillManager sm) => BreakWall(sm);

    void BreakWall(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        SkillObject wall = sm.Get<SkillObject>(WallKey);
        if (wall) wall.Release();
        sm.Remove(WallKey);
    }
}
