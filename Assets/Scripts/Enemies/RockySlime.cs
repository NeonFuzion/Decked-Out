using System.Linq;
using UnityEngine;

/// <summary>
/// Rocky Slime. State machine:
/// Idle → Bursting → Idle when the player is near (one animation, so no wind-up);
/// Idle → WindingUp → Executing → Idle when the player is far: WindingUp stores the jump target
/// (for windUpTime seconds), Executing is the jump (invincible) and its landing, which hits the player if close.
/// A stagger or stun from any state returns it to Idle.
/// </summary>
public class RockySlime : Enemy
{
    [SerializeField] int projectileCount;
    [SerializeField] float jumpTime, attackCooldown, jumpThreshold, minProjectileDistance, maxProjectileDistance, projectileAngleRange;
    [Tooltip("Seconds between picking a jump (the target is stored then) and leaving the ground. 0 jumps at once; raise it to give the player a tell.")]
    [SerializeField] float windUpTime = 0f;
    [SerializeField] GameObject prefabNatureProjectile, prefabEarthProjectile;
    [Tooltip("Elements of the Earth and Nature projectiles (the melee jump uses Attack Element).")]
    [SerializeField] ElementSO earthProjectileElement, natureProjectileElement;

    float currentJumpTime, currentAttackCooldown, windUpTimer;
    bool landing;
    readonly int landingAnim = Animator.StringToHash("SlimeLanding"),
                 launchingAnim = Animator.StringToHash("RockyBurst"),
                 bounceAnim = Animator.StringToHash("SlimeBounce");

    Shooter shooter;
    RockySlimeState rockyState;
    Vector2 targetPos;

    protected override int IdleAnim => Animator.StringToHash("SlimeIdle");

    new void Start()
    {
        base.Start();

        currentAttackCooldown = 0;
        currentJumpTime = 0;
        rockyState = RockySlimeState.Idle;
        targetPos = Vector2.zero;

        shooter = GetComponent<Shooter>();
    }

    void Update()
    {
        if (IsStaggered) return;

        if (!target) SearchTarget(transform.position, detectDistance);

        switch (rockyState)
        {
            case RockySlimeState.Idle:
                currentAttackCooldown -= Time.deltaTime;

                if (currentAttackCooldown > 0) break;
                if (!target) break;
                if (Vector2.Distance(transform.position, target.position) >= jumpThreshold) BeginWindUp();
                else Burst();
                break;
            case RockySlimeState.WindingUp:
                windUpTimer -= Time.deltaTime;
                if (windUpTimer <= 0) ExecuteJump();
                break;
            case RockySlimeState.Executing:
                if (landing) break;   // waiting for the landing animation's OnLanding
                currentJumpTime -= Time.deltaTime;
                MovementToPosition(targetPos);

                if (currentJumpTime < 0 || !target || Vector3.Distance(targetPos, transform.position) < 1.75f)
                {
                    landing = true;
                    animator.CrossFade(landingAnim, 0, 0);
                }
                break;
        }
    }

    // ── Jump: wind-up, then execute ─────────────────────

    /// <summary>Stores where to jump; the jump starts when the wind-up time is up.</summary>
    void BeginWindUp()
    {
        targetPos = target.position;
        windUpTimer = windUpTime;
        rockyState = RockySlimeState.WindingUp;
        if (windUpTime <= 0) ExecuteJump();
    }

    void ExecuteJump()
    {
        animator.CrossFade(bounceAnim, 0, 0);
        currentJumpTime = jumpTime;
        landing = false;
        rockyState = RockySlimeState.Executing;
        SetInvincibility(true);
        movementScript.SetMobile();
    }

    // Animation event (SlimeLanding, through EventTrigger): the landing impact, which ends the jump.
    public void OnLanding()
    {
        if (IsStaggered) return;
        ResetToIdle();

        if (!target) return;
        if (Vector2.Distance(target.position, transform.position) > 1.5f) return;
        DealDamage(target.gameObject, new DamageInfo(attack, attackElement, transform.position) { Knockback = knockback });
    }

    // ── Burst: a single animation ────────────────────────

    void Burst()
    {
        animator.CrossFade(launchingAnim, 0, 0);
        rockyState = RockySlimeState.Bursting;
    }

    // Animation event (RockyBurst, through EventTrigger).
    public void FireProjectiles()
    {
        if (IsStaggered || !target) return;
        bool projectileRandom = Random.value > 0.5f;
        float targetAngle = Mathf.Atan2(target.position.y - transform.position.y, target.position.x - transform.position.x);
        GameObject prefabProjectile = projectileRandom ? prefabEarthProjectile : prefabNatureProjectile;
        ElementSO element = projectileRandom ? earthProjectileElement : natureProjectileElement;

        for (float i = 0; i < projectileCount; i++)
        {
            float magnitude = Random.Range(minProjectileDistance, maxProjectileDistance);
            float baseAngle = i / projectileCount * 2 * Mathf.PI;
            float range = projectileAngleRange * Mathf.PI / 180;
            float angleOffset = Random.Range(-range, range);
            float angle = targetAngle + angleOffset + baseAngle;
            Vector3 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 targetPosition = direction * magnitude + transform.position;

            shooter.FireProjectile(prefabProjectile, targetPosition, out Projectile projectile, FiringMode.FirePoint);
            projectile.OnHit.AddListener((Collider2D[] colliders, Projectile projectile) => DealProjectileDamage(colliders, projectile, element));
        }
    }

    // Animation event (RockyBurst, last frame, through EventTrigger).
    public void FinishAttack()
    {
        if (IsStaggered) return;
        ResetToIdle();
    }

    void DealProjectileDamage(Collider2D[] colliders, Projectile projectile, ElementSO element)
    {
        if (!target || colliders.Count(collider => collider.transform == target) == 0) return;
        int damage = Mathf.RoundToInt(attack * 0.8f);
        DealDamage(target.gameObject, DamageInfo.RangedMagic(damage, element, projectile.transform.position));

        if (!projectile.gameObject) return;
        Destroy(projectile.gameObject);
    }

    // ── Interrupts ───────────────────────────────────────

    void ResetToIdle()
    {
        SetInvincibility(false);
        movementScript.SetImmobile();
        rockyState = RockySlimeState.Idle;
        landing = false;
        currentAttackCooldown = attackCooldown;
        animator.CrossFade(IdleAnim, 0, 0);
    }

    public override void OnStagger()
    {
        base.OnStagger();
        SetInvincibility(false);
    }

    public override void OnStaggerEnd()
    {
        base.OnStaggerEnd();
        ResetToIdle();
        currentAttackCooldown = 0;
    }

    /// <summary>A stun cuts off the jump's or burst's animation events, so start over from Idle when it ends.</summary>
    protected override void OnStunChanged(bool stunned)
    {
        if (stunned) SetInvincibility(false);
        else
        {
            ResetToIdle();
            currentAttackCooldown = 0;
        }
    }

    public enum RockySlimeState { None, Idle, Bursting, WindingUp, Executing }
}
