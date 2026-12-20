using UnityEngine;

/// <summary>
/// Lash (Chained, Physical, Melee): a quick, refined version of your class's light attack: your weapon's next attack
/// swings faster and its hit deals bonus damage. Costs Adrenaline. No clip of its own: it uses the weapon's attack.
/// (Becomes the Character's light attack once the Character class exists.)
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Lash")]
public class LashSO : SkillTomeSO
{
    [SerializeField] float damageBonus = 1.5f, staggerBonus = 1.2f, attackSpeedBonus = 0.5f, attackSpeedDuration = 0.8f;

    public override bool IsInstant => true;

    public override void CastInstant(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        Buff(sm, PlayerStat.AttackSpeed, attackSpeedBonus, attackSpeedDuration);
        sm.Player.SetNextAttackBonus(damageBonus, staggerBonus);
    }

    /// <summary>Swings the weapon once the instant cast has ended, so the weapon isn't locked by it.</summary>
    public override void AfterInstantCast(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        WeaponParent weapon = sm.GetComponentInChildren<WeaponParent>();
        if (!weapon) weapon = FindAnyObjectByType<WeaponParent>();
        if (weapon) weapon.Attack();
    }
}
