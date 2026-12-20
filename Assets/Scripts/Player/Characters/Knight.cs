using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The Knight: a sword. Each combo step plays a swing on the weapon and a slash effect in front of it,
/// then hits everything in a circle <see cref="attackRange"/> ahead.
/// </summary>
public class Knight : Character
{
    [Header("Sword")]
    [SerializeField] float attackRange = 1;
    [Tooltip("Slash effect played with each combo step, in the same order as the combo.")]
    [SerializeField] List<string> slashAnimations = new ();

    public float AttackRange => attackRange;

    public override void SetUpWeapon(WeaponParent weapon)
    {
        if (weapon is null) throw new System.ArgumentNullException(nameof(weapon));
        if (weapon.DamageOrigin) weapon.DamageOrigin.localPosition = Vector3.right * attackRange;
        if (weapon.Slash)
        {
            weapon.Slash.parent.localPosition = Vector3.right * attackRange;
            weapon.Slash.localScale = Vector3.one * attackRange;
        }
    }

    public override void PlayAttack(WeaponParent weapon, int index)
    {
        if (weapon is null) throw new System.ArgumentNullException(nameof(weapon));
        Animator animator = weapon.WeaponAnimator;
        animator.SetFloat("AttackSwingSpeed", AttackSpeed);
        animator.CrossFade(ComboStep(index).Animation, 0, 0);

        Transform slash = weapon.Slash;
        Animator slashAnimator = weapon.SlashAnimator;
        if (!slash || !slashAnimator || slashAnimations.Count == 0) return;
        slash.position = weapon.transform.position + weapon.transform.right * (attackRange + 1);
        slash.localScale = Vector3.one * (attackRange + 1);
        slashAnimator.SetFloat("AtkSpdMulti", AttackSpeed);
        slashAnimator.CrossFade(slashAnimations[Mathf.Clamp(index, 0, slashAnimations.Count - 1)], 0, 0);
    }

    public override void AttackHit(WeaponParent weapon, int index, Vector2 mousePosition)
    {
        if (weapon is null) throw new System.ArgumentNullException(nameof(weapon));
        Transform t = weapon.transform;
        AttackSequenceData step = ComboStep(index);
        Collider2D[] hits = Physics2D.OverlapCircleAll(t.position + t.right * attackRange, attackRange + 0.5f);
        AttackData attack = new (Element, t.position, step.Damage, step.Stagger, Knockback);
        if (Player) Player.DealDamage(hits, attack);
    }
}
