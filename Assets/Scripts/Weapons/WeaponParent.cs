using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// The player's weapon object: aims it, and runs the light-attack combo (input, combo index, animation events).
/// What the attack looks like and what it hits come from the player's <see cref="Character"/>.
/// </summary>
public class WeaponParent : MonoBehaviour
{
    [SerializeField] SpriteRenderer weaponSpriteRenderer;
    [SerializeField] Transform slash, damageOrigin;
    [SerializeField] Animator slashAnimator;
    [SerializeField] UnityEvent onAttack, onEnemyHit, onKill;

    bool attacking;
    int curAnimIndex;

    Character character;
    SkillManager skillManager;
    Player player;
    Animator animator;
    Vector2 mousePosition;

    public Character Character => character;
    public Animator WeaponAnimator => animator;
    public Animator SlashAnimator => slashAnimator;
    public Transform Slash => slash;
    public Transform DamageOrigin => damageOrigin;

    void Start()
    {
        animator = transform.GetChild(1).GetComponent<Animator>();
        player = GetComponentInParent<Player>();
        skillManager = GetComponentInParent<SkillManager>();
        SetCharacter(player ? player.Character : GetComponentInParent<Character>());
    }

    void Update()
    {
        if (!character) return;
        mousePosition = MainCamera.MouseWorldPosition();

        switch (character.WeaponHoldStyle)
        {
            case WeaponHoldStyle.Mouse:
                if (attacking) break;
                Vector2 direction = (Vector3)mousePosition - transform.position;
                weaponSpriteRenderer.sortingOrder = -(int)Mathf.Sign(direction.y);
                transform.right = direction.normalized;
                break;
            case WeaponHoldStyle.Static:
                transform.right = Vector2.right * Mathf.Sign(mousePosition.x);
                break;
        }
    }

    public void Attack()
    {
        if (attacking || !character || character.ComboLength == 0) return;
        if (skillManager && skillManager.IsCasting) return;   // skills lock weapon attacks
        if (player && !player.CanAttack) return;              // Warp, Stunned, Disarmed

        attacking = true;
        if (player)
        {
            float speed = player.AttackSpeedMultiplier;
            if (animator) animator.speed = speed;
            if (slashAnimator) slashAnimator.speed = speed;
        }

        onAttack?.Invoke();
        character.PlayAttack(this, curAnimIndex);
    }

    /// <summary>Animation event (DealDamage) from the weapon's attack clip.</summary>
    public void OnAttackHit()
    {
        if (character) character.AttackHit(this, curAnimIndex, mousePosition);
    }

    public void OnAttackFinish()
    {
        OnWeaponIdle();
        if (slashAnimator) slashAnimator.CrossFade("Idle", 0, 0);
    }

    public void OnWeaponIdle()
    {
        if (!attacking || !character) return;
        attacking = false;
        string lastAnimation = character.ComboStep(curAnimIndex).Animation;
        curAnimIndex = character.NextComboIndex(curAnimIndex);

        if (!lastAnimation.Equals(character.ComboStep(curAnimIndex).Animation)) return;
        animator.CrossFade("WeaponIdle", 0, 0);
    }

    void SetCharacter(Character newCharacter)
    {
        character = newCharacter;
        if (animator) animator.CrossFade("WeaponIdle", 0, 0);
        attacking = false;
        curAnimIndex = 0;
        if (!character) { Debug.LogWarning("WeaponParent: the player has no Character, so it has no weapon.", this); return; }

        weaponSpriteRenderer.sprite = character.WeaponSprite;
        character.SetUpWeapon(this);
    }
}
