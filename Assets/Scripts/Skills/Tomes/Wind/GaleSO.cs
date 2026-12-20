using UnityEngine;

/// <summary>
/// Gale (Wind, Magic, Ranged): a wide wall of wind that moves forward, pushing enemies back and
/// destroying enemy projectiles it passes through.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Low, knockback High).
/// Clip GaleCast: GustReleased, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Gale")]
public class GaleSO : SkillTomeSO
{
    [SerializeField] GameObject windWall;
    [SerializeField] float width = 5f, depth = 1f, speed = 12f, range = 10f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.GustReleased:
                SkillObject wall = SpawnObject(sm, windWall, FrontOfSelf(sm, 1f), AimAngle(sm), range / speed);
                wall.Kind = "wall";
                wall.Direction = sm.AimDirection;
                wall.Speed = speed;
                wall.BoxSize = new Vector2(width, depth);
                wall.ContactHits = true;
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject wall, Collider2D enemy) => Hit(wall, enemy, HitData(0));

    /// <summary>Destroys enemy projectiles inside the wall. (Projectile has no owner, so the player's own projectiles are spared only by distance.)</summary>
    public override void UpdateObject(SkillObject wall)
    {
        if (wall is null) throw new System.ArgumentNullException(nameof(wall));
        float angle = Mathf.Atan2(wall.Direction.y, wall.Direction.x) * Mathf.Rad2Deg;
        foreach (Collider2D c in Physics2D.OverlapBoxAll(wall.Position, new Vector2(depth, width), angle))
        {
            Projectile projectile = c.GetComponentInParent<Projectile>();
            if (projectile && wall.Owner && Vector2.Distance(projectile.transform.position, wall.Owner.transform.position) > 1.5f)
                Destroy(projectile.gameObject);
        }
    }
}
