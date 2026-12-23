using System.Collections.Generic;
using UnityEngine;

public class TreeSpirit : Enemy
{
    [Header("Combat")]
    [SerializeField] float attackCooldown = 5f;

    [Header("Physical Slam")]
    [SerializeField] float meleeRange = 2.5f;
    [SerializeField] float slamRadius = 2.5f;
    [SerializeField] ParticleSystem slamEffect;

    [Header("Nature Attack")]
    [SerializeField] float natureAttackRange = 8f;
    [SerializeField] GameObject prefabNatureProjectile;
    [Tooltip("Element of the nature projectiles (the slam uses Attack Element).")]
    [SerializeField] ElementSO projectileElement;
    [SerializeField] int projectileCount = 3;
    [SerializeField] float projectileSpreadAngle = 25f;

    [Header("Nature Heal")]
    [SerializeField] float healRange = 6f;
    [SerializeField] int healAmount = 30;
    [SerializeField] float groupingOffset = 2f;
    [SerializeField] ParticleSystem healAuraEffect;

    readonly int walkAnim = Animator.StringToHash("TreeSpiritWalk");
    readonly int windUpAnim = Animator.StringToHash("TreeSpiritWindUp");
    readonly int slamAnim = Animator.StringToHash("TreeSpiritSlam");
    readonly int natureAttackAnim = Animator.StringToHash("TreeSpiritNatureAttack");
    readonly int healAnim = Animator.StringToHash("TreeSpiritHeal");

    protected override int IdleAnim => Animator.StringToHash("TreeSpiritIdle");

    TreeSpiritState state;
    TreeSpiritAbility pendingAbility;
    float currentCooldown;
    Shooter shooter;
    bool wasMoving;

    new void Start()
    {
        base.Start();
        state = TreeSpiritState.Idle;
        currentCooldown = attackCooldown;
        shooter = GetComponent<Shooter>();
    }

    void Update()
    {
        SearchTarget(transform.position, detectDistance);

        // Stunned or staggered: stand still and don't count down to the next ability.
        if (IsStaggered)
        {
            movementScript.SetMovement(Vector2.zero);
            if (wasMoving)
            {
                animator.CrossFade(IdleAnim, 0, 0);
                wasMoving = false;
            }
            return;
        }

        if (state != TreeSpiritState.Idle) return;
        bool isMoving = target != null && !IsStaggered;
        if (isMoving != wasMoving)
        {
            animator.CrossFade(isMoving ? walkAnim : IdleAnim, 0, 0);
            wasMoving = isMoving;
        }
        if (!target)
        {
            movementScript.SetMovement(Vector2.zero);
            return;
        }
        MovementToTarget();
        currentCooldown -= Time.deltaTime;

        if (currentCooldown > 0) return;
        SelectAbility();
    }

    void SelectAbility()
    {
        if (!target) return;
        float distToPlayer = Vector2.Distance(transform.position, target.position);
        List<TreeSpiritAbility> pool = new() { TreeSpiritAbility.NatureAttack };
        if (distToPlayer <= meleeRange) pool.Add(TreeSpiritAbility.Physical);
        if (HasNearbyAllies()) pool.Add(TreeSpiritAbility.NatureHeal);
        pendingAbility = pool[Random.Range(0, pool.Count)];
        BeginWindUp();
    }

    void BeginWindUp()
    {
        state = TreeSpiritState.WindingUp;
        movementScript.SetMovement(Vector2.zero);
        animator.CrossFade(windUpAnim, 0, 0);
    }

    // Animation event: end of wind-up animation
    public void ExecuteAbility()
    {
        if (IsStaggered) return;
        state = TreeSpiritState.Executing;
        int animation = -1;
        switch (pendingAbility)
        {
            case TreeSpiritAbility.Physical: animation = slamAnim; break;
            case TreeSpiritAbility.NatureAttack: animation = natureAttackAnim; break;
            case TreeSpiritAbility.NatureHeal: animation = healAnim; break;
        }
        animator.CrossFade(animation, 0, 0);
    }

    // Animation event: slam impact frame
    public void SlamHit()
    {
        if (IsStaggered) return;
        slamEffect.Play();
        foreach (Collider2D hitCollider in Physics2D.OverlapCircleAll(transform.position, slamRadius))
        {
            if (!hitCollider.GetComponent<Player>()) continue;
            DealDamage(hitCollider.gameObject, new DamageInfo(attack, attackElement, transform.position) { Knockback = knockback });
        }
    }

    // Animation event: nature projectile fire frame
    public void FireNatureProjectiles()
    {
        if (IsStaggered || !target) return;
        Vector2 deltaPosition = target.position - transform.position;
        float baseAngle = Mathf.Atan2(deltaPosition.y, deltaPosition.x);
        float halfSpread = projectileSpreadAngle * 0.5f * Mathf.Deg2Rad;

        for (float i = 0; i < projectileCount; i++)
        {
            float t = i / (projectileCount - 1) - 0.5f;
            float angle = baseAngle + t * halfSpread * 2f;
            Vector2 dir = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 targetPos = (Vector2)transform.position + dir * natureAttackRange;

            shooter.FireProjectile(prefabNatureProjectile, targetPos, out Projectile projectile, FiringMode.FirePoint);
            projectile.OnHit.AddListener((cols, proj) => DealNatureProjectileDamage(cols, proj));
        }
    }

    void DealNatureProjectileDamage(Collider2D[] colliders, Projectile projectile)
    {
        foreach (Collider2D hitCollider in colliders)
        {
            if (!hitCollider.GetComponent<Player>()) continue;
            DealDamage(hitCollider.gameObject, DamageInfo.RangedMagic(attack, projectileElement, projectile.transform.position));
            Destroy(projectile.gameObject);
            return;
        }
    }

    // Animation event: heal pulse frame
    public void HealAllies()
    {
        if (IsStaggered) return;
        healAuraEffect.Play();
        foreach (Collider2D nearby in Physics2D.OverlapCircleAll(transform.position, healRange))
        {
            Enemy enemy = nearby.GetComponent<Enemy>();

            if (!enemy || enemy == this) continue;
            nearby.GetComponent<Health>()?.Heal(healAmount);
        }
        health.Heal(healAmount / 2);
    }

    // Animation event: end of any attack animation
    public void FinishAbility()
    {
        animator.CrossFade(IdleAnim, 0, 0);
        
        if (IsStaggered) return;
        state = TreeSpiritState.Idle;
        currentCooldown = attackCooldown;
        wasMoving = false;
    }

    // Other enemies can call this to find the rally position behind the Tree Spirit
    public Vector2 GetGroupingPosition()
    {
        if (!target) return transform.position;
        Vector2 away = ((Vector2)transform.position - (Vector2)target.position).normalized;
        return (Vector2)transform.position + away * groupingOffset;
    }

    bool HasNearbyAllies()
    {
        foreach (Collider2D nearby in Physics2D.OverlapCircleAll(transform.position, healRange))
        {
            Enemy enemy = nearby.GetComponent<Enemy>();
            if (enemy && enemy != this) return true;
        }
        return false;
    }

    public override void OnStagger()
    {
        base.OnStagger();
        slamEffect.Stop();
        healAuraEffect.Stop();
        wasMoving = false;
    }

    protected override void OnStunChanged(bool stunned)
    {
        if (stunned)
        {
            movementScript.SetMovement(Vector2.zero);
            slamEffect.Stop();
            healAuraEffect.Stop();
            wasMoving = false;
            return;
        }
        // A stun mid wind-up cancels the ability (its animation events bail out), so start over from Idle.
        state = TreeSpiritState.Idle;
        currentCooldown = attackCooldown * 0.5f;
        wasMoving = false;
    }

    public override void OnStaggerEnd()
    {
        base.OnStaggerEnd();
        state = TreeSpiritState.Idle;
        currentCooldown = attackCooldown * 0.5f;
    }

    enum TreeSpiritState { Idle, WindingUp, Executing }
    enum TreeSpiritAbility { Physical, NatureAttack, NatureHeal }
}
