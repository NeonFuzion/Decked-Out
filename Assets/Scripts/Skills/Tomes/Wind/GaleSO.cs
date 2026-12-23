using UnityEngine;

/// <summary>
/// Gale (Wind, Magic, Ranged): a wide wall of wind that moves forward, pushing enemies back and
/// destroying enemy projectiles it passes through.
/// Disruption Attack: fans the flames. Burned enemies it hits spread a burn to enemies around them.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Low, knockback High).
/// Clip GaleCast: GustReleased, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Gale")]
public class GaleSO : DisruptionAttackSO
{
    [SerializeField] GameObject windWall;
    [SerializeField] Debuff burned;
    [Tooltip("Burn spread from each Burned enemy hit: radius, seconds, and damage per tick (scaled by Disruption Affinity).")]
    [SerializeField] float spreadRadius = 2.5f, spreadDuration = 4f, spreadDamage = 3f;
    [SerializeField] float width = 5f, depth = 1f, speed = 12f, range = 10f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.GustReleased:
                SkillObject wall = SpawnObject(skillManager, windWall, FrontOfSelf(skillManager, 1f), AimAngle(skillManager), range / speed);
                wall.Kind = "wall";
                wall.Direction = skillManager.AimDirection;
                wall.Speed = speed;
                wall.BoxSize = new Vector2(width, depth);
                wall.ContactHits = true;
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject wall, Collider2D enemy)
    {
        Hit(wall, enemy, HitData(0));
        if (!wall || !wall.Caster || !Has(enemy, burned)) return;
        float strength = Disrupt(wall.Caster, spreadDamage);
        foreach (Collider2D other in Targets.Circle(enemy.transform.position, spreadRadius, wall.Caster.transform))
        {
            if (other == enemy) continue;
            // Potency is already in the strength (reaction), so the new burn isn't amplified a second time.
            DebuffManager statuses = StatusesOf(other);
            if (statuses) statuses.InflictDebuff(burned, spreadDuration, strength);
        }
    }

    /// <summary>Destroys enemy projectiles inside the wall. (Projectile has no owner, so the player's own projectiles are spared only by distance.)</summary>
    public override void UpdateObject(SkillObject wall)
    {
        if (wall is null) throw new System.ArgumentNullException(nameof(wall));
        float angle = Mathf.Atan2(wall.Direction.y, wall.Direction.x) * Mathf.Rad2Deg;
        foreach (Collider2D caught in Physics2D.OverlapBoxAll(wall.Position, new Vector2(depth, width), angle))
        {
            Projectile projectile = caught.GetComponentInParent<Projectile>();
            if (projectile && wall.Owner && Vector2.Distance(projectile.transform.position, wall.Owner.transform.position) > 1.5f)
                Destroy(projectile.gameObject);
        }
    }
}
