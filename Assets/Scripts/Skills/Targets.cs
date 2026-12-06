using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Targeting helpers for skills. Each returns the colliders of things a skill can hit
/// (anything with Health, Stagger, Movement or DebuffManager that isn't friendly),
/// one collider per target, never the caster itself.
/// </summary>
public static class Targets
{
    /// <summary>Everything hittable within a radius.</summary>
    public static List<Collider2D> Circle(Vector2 center, float radius, Transform caster = null)
    {
        return Filter(Physics2D.OverlapCircleAll(center, radius), caster);
    }

    /// <summary>Everything hittable within range and within angle degrees (total width) of direction.</summary>
    public static List<Collider2D> Cone(Vector2 origin, Vector2 direction, float range, float angle, Transform caster = null)
    {
        float halfAngle = angle / 2f;
        return Circle(origin, range, caster)
            .Where(c => Vector2.Angle(direction, (Vector2)c.transform.position - origin) <= halfAngle)
            .ToList();
    }

    /// <summary>Everything hittable inside a rectangle starting at origin and running length along direction.</summary>
    public static List<Collider2D> Line(Vector2 origin, Vector2 direction, float length, float width, Transform caster = null)
    {
        direction = direction.sqrMagnitude > 0 ? direction.normalized : Vector2.right;
        Vector2 center = origin + direction * (length / 2f);
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        return Filter(Physics2D.OverlapBoxAll(center, new Vector2(length, width), angle), caster);
    }

    /// <summary>Everything hittable between two radii.</summary>
    public static List<Collider2D> Ring(Vector2 center, float innerRadius, float outerRadius, Transform caster = null)
    {
        return Circle(center, outerRadius, caster)
            .Where(c => Vector2.Distance(center, c.transform.position) >= innerRadius)
            .ToList();
    }

    /// <summary>The n closest hittable targets within range.</summary>
    public static List<Collider2D> Nearest(Vector2 origin, int n, float range, Transform caster = null)
    {
        return Circle(origin, range, caster)
            .OrderBy(c => ((Vector2)c.transform.position - origin).sqrMagnitude)
            .Take(Mathf.Max(n, 0))
            .ToList();
    }

    /// <summary>The target with the most HP within range, or null.</summary>
    public static Collider2D HighestHP(Vector2 origin, float range, Transform caster = null)
    {
        return Circle(origin, range, caster)
            .Where(c => c.TryGetComponent(out Health _))
            .OrderByDescending(c => c.GetComponent<Health>().HP)
            .FirstOrDefault();
    }

    /// <summary>
    /// A chain of targets: starts at first, then repeatedly jumps to the closest target not yet in the chain
    /// within jumpRange of the last one. Returns at most jumps + 1 targets.
    /// </summary>
    public static List<Collider2D> Chain(Collider2D first, int jumps, float jumpRange, Transform caster = null)
    {
        List<Collider2D> chain = new ();
        if (!first) return chain;
        chain.Add(first);

        for (int i = 0; i < jumps; i++)
        {
            Vector2 from = chain[chain.Count - 1].transform.position;
            Collider2D next = Circle(from, jumpRange, caster)
                .Where(c => !chain.Contains(c))
                .OrderBy(c => ((Vector2)c.transform.position - from).sqrMagnitude)
                .FirstOrDefault();
            if (!next) break;
            chain.Add(next);
        }
        return chain;
    }

    /// <summary>True if a skill can hit this collider: it can take hits, it isn't friendly and it isn't the caster.</summary>
    public static bool IsHittable(Collider2D collider, Transform caster = null)
    {
        if (!collider) return false;
        if (caster && collider.transform.IsChildOf(caster)) return false;

        Being being = collider.GetComponentInParent<Being>();
        if (being && being.BeingType == BeingType.Friendly) return false;

        return collider.TryGetComponent(out HitReceiver _) || collider.TryGetComponent(out Health _)
            || collider.TryGetComponent(out Stagger _) || collider.TryGetComponent(out Movement _)
            || collider.TryGetComponent(out DebuffManager _);
    }

    static List<Collider2D> Filter(Collider2D[] colliders, Transform caster)
    {
        List<Collider2D> result = new ();
        HashSet<GameObject> seen = new ();
        foreach (Collider2D c in colliders)
        {
            if (!IsHittable(c, caster)) continue;
            if (!seen.Add(c.gameObject)) continue;   // one entry per object, even with several colliders
            result.Add(c);
        }
        return result;
    }
}
