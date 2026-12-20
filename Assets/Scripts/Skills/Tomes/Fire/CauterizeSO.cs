using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cauterize (Fire, Physical, Melee): a blade of fire forms in your hand, you lunge at the nearest enemy and stab
/// it; the stab bursts into an explosion of fire that hits the closest enemies around it. More current Mana = more
/// damage. With no enemy in lunge range the blade never forms: the cast fizzles into a puff of smoke.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger High, status Burned 30s).
/// Clip CauterizeCast: Stab (lunge starts; the strike lands on arrival), Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Cauterize")]
public class CauterizeSO : SkillTomeSO
{
    [SerializeField] int targetCount = 3;
    [Tooltip("Radius of the explosion around the stabbed point: the closest Target Count enemies in it are hit.")]
    [SerializeField] float range = 2.5f;
    [Tooltip("Damage multiplier at full Mana (scales linearly from 1 at empty).")]
    [SerializeField] float fullManaMultiplier = 3f;

    [Header("Lunge")]
    [Tooltip("How far away an enemy can be and still be lunged at.")]
    [SerializeField] float lungeRange = 6f;
    [SerializeField] float lungeTime = 0.12f;
    [Tooltip("Where the lunge stops, short of the enemy's centre (the sword's reach).")]
    [SerializeField] float stopDistance = 3f;

    [Header("Visuals")]
    [Tooltip("The fire sword, held in front of the player and pointing at the target.")]
    [SerializeField] GameObject fireSword;
    [Tooltip("The burst of fire where the sword stabs.")]
    [SerializeField] GameObject explosionEffect;
    [Tooltip("How far in front of the player the smoke (the tome's Smoke Effect) puffs up when there's no enemy in range.")]
    [SerializeField] float smokeOffset = 0.8f;
    [SerializeField] float swordLinger = 0.3f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Stab:
                float manaShare = sm.Player.MaxMana > 0 ? sm.Player.CurrentMana / sm.Player.MaxMana : 0;
                float multiplier = Mathf.Lerp(1, fullManaMultiplier, manaShare);
                Lunge(sm, multiplier);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    void Lunge(SkillManager sm, float multiplier)
    {
        List<Collider2D> nearest = Targets.Nearest(sm.Position, 1, lungeRange, sm.transform);
        Collider2D target = nearest.Count > 0 ? nearest[0] : null;
        if (!target)
        {
            // Nothing to burn: the blade sputters out in a puff of smoke.
            SpawnSmoke(sm, sm.Position + sm.AimDirection * smokeOffset);
            return;
        }

        Vector2 toTarget = (Vector2)target.bounds.center - sm.Position;
        Vector2 direction = toTarget.sqrMagnitude > 0.0001f ? toTarget.normalized : sm.AimDirection;
        Vector2 strikePoint = target.bounds.center;

        // The sword is drawn pointing at the target and moves with the player through the lunge.
        SkillObject sword = SpawnObject(sm, fireSword, sm.Position, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg, lungeTime + swordLinger);
        sword.IsVisualOnly = true;
        sword.FollowCaster = true;
        sword.Direction = direction;

        Vector2 stop = strikePoint - direction * stopDistance;
        if (Vector2.Dot(stop - sm.Position, direction) > 0.1f)
            sm.DashTo(stop, lungeTime, 0.6f, null, () => Strike(sm, target ? (Vector2)target.bounds.center : strikePoint, multiplier));
        else
            Strike(sm, strikePoint, multiplier);   // already in reach
    }

    void Strike(SkillManager sm, Vector2 point, float multiplier)
    {
        SpawnVisual(sm, explosionEffect, point, 0, 1.2f);
        Hit(sm, Targets.Nearest(point, targetCount, range, sm.transform), HitData(0).Scaled(multiplier), sm.Position);
    }
}
