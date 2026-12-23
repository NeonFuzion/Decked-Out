using UnityEngine;

/// <summary>
/// What one enemy attack deals, bundled so Enemy.DealDamage takes the target and this.
/// Build it with the constructor and set the optional parts with an initializer:
/// <c>new DamageInfo(attack, attackElement, transform.position) { Knockback = knockback }</c>,
/// or <see cref="RangedMagic"/> for projectiles, beams and lasers.
/// </summary>
public struct DamageInfo
{
    /// <summary>Damage before the target's defense.</summary>
    public int Damage;
    /// <summary>Element of the hit. Null = untyped.</summary>
    public ElementSO Element;
    /// <summary>World point the hit comes from: knockback pushes away from it, damage numbers fly away from it.</summary>
    public Vector2 Origin;
    /// <summary>Knockback strength (1 = normal, 0 = none).</summary>
    public int Knockback;
    /// <summary>True for projectiles, beams and lasers. Melee hits miss a Flying player and can be Parried.</summary>
    public bool IsRanged;
    /// <summary>Magic hits are reduced by Magic Protection and absorbed by Reroute.</summary>
    public AttackType AttackType;

    /// <summary>A physical melee hit with normal knockback.</summary>
    public DamageInfo(int damage, ElementSO element, Vector2 origin)
    {
        Damage = damage;
        Element = element;
        Origin = origin;
        Knockback = 1;
        IsRanged = false;
        AttackType = AttackType.Physical;
    }

    /// <summary>A ranged magic hit (projectile, beam, laser) with normal knockback.</summary>
    public static DamageInfo RangedMagic(int damage, ElementSO element, Vector2 origin)
        => new (damage, element, origin) { IsRanged = true, AttackType = AttackType.Magic };
}
