using UnityEngine;

/// <summary>
/// Bird. State machine: Idle → WindingUp → Executing → Idle, or → Resting → Idle.
/// Idle flies toward the player; in charge range it winds up (telegraph: stops and stores its aim),
/// then Executing is the charge, which hits the player once on contact. A charge that ends far from the
/// player rests for chargeCooldown first. A stagger or stun from any state returns it to Idle.
/// </summary>
public class Bird : Enemy
{
    [SerializeField] int chargeSpeed, minChargeDistance, chargeCooldown;
    [SerializeField] float chargeDuration, telegraphDuration;

    readonly int chargingAnim = Animator.StringToHash("Charging");

    BirdState birdState;
    Vector2 storedAim;
    float stateTimer;
    bool damageDealt;

    protected override int IdleAnim => Animator.StringToHash("Flapping");

    new void Start()
    {
        base.Start();
        birdState = BirdState.Idle;
        damageDealt = true;
    }

    void Update()
    {
        SearchTarget(transform.position, detectDistance);
        if (IsStaggered) return;

        switch (birdState)
        {
            case BirdState.Idle:
                if (!target) break;
                FaceTarget();
                if (Vector2.Distance(transform.position, target.position) >= minChargeDistance)
                {
                    MovementToTarget();
                    break;
                }
                BeginWindUp();
                break;

            case BirdState.WindingUp:
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0) ExecuteCharge();
                break;

            case BirdState.Executing:
                stateTimer -= Time.deltaTime;
                CheckChargeHit();
                if (stateTimer <= 0) EndCharge();
                break;

            case BirdState.Resting:
                if (target) FaceTarget();
                stateTimer -= Time.deltaTime;
                if (stateTimer <= 0) birdState = BirdState.Idle;
                break;
        }
    }

    void FaceTarget() => transform.localScale = new(Mathf.Sign(transform.position.x - target.position.x), 1);

    /// <summary>Telegraph: stops and stores where the player is, in case it's lost by the time the charge starts.</summary>
    void BeginWindUp()
    {
        birdState = BirdState.WindingUp;
        storedAim = target.position;
        stateTimer = telegraphDuration;
        movementScript.SetMovement(Vector2.zero);
        animator.CrossFade(chargingAnim, 0, 0);
    }

    /// <summary>Dashes at the player (or the stored aim if the player is gone).</summary>
    void ExecuteCharge()
    {
        Vector2 aim = target ? (Vector2)target.position : storedAim;
        movementScript.SetMovement((aim - (Vector2)transform.position).normalized * chargeSpeed);
        birdState = BirdState.Executing;
        stateTimer = chargeDuration;
        damageDealt = false;
    }

    void CheckChargeHit()
    {
        if (damageDealt || !target) return;
        Collider2D collision = Physics2D.OverlapCircle(transform.position, 1);
        if (!collision || collision.transform != target) return;
        damageDealt = true;
        DealDamage(collision.gameObject, new DamageInfo(attack, attackElement, transform.position));
    }

    /// <summary>Back to Idle; a charge that ended far from the player rests first.</summary>
    void EndCharge()
    {
        movementScript.SetMovement(Vector2.zero);
        animator.CrossFade(IdleAnim, 0, 0);
        Vector2 aim = target ? (Vector2)target.position : storedAim;
        if (Vector2.Distance(transform.position, aim) > minChargeDistance)
        {
            birdState = BirdState.Resting;
            stateTimer = chargeCooldown;
        }
        else birdState = BirdState.Idle;
    }

    void ResetToIdle()
    {
        birdState = BirdState.Idle;
        damageDealt = true;
        movementScript.SetMovement(Vector2.zero);
    }

    public override void OnStaggerEnd()
    {
        base.OnStaggerEnd();
        ResetToIdle();
    }

    protected override void OnStunChanged(bool stunned)
    {
        if (!stunned) ResetToIdle();
    }

    enum BirdState { Idle, WindingUp, Executing, Resting }
}
