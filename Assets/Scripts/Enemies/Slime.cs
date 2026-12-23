using UnityEngine;

/// <summary>
/// Slime. State machine: Idle → WindingUp → Executing → Idle.
/// Idle waits out the jump cooldown; WindingUp stores the jump target (for windUpTime seconds);
/// Executing is the jump itself (invincible, hopping at the stored spot) and its landing, which hits
/// the player if close and returns to Idle. A stagger or stun from any state returns it to Idle.
/// </summary>
public class Slime : Enemy
{
    [SerializeField] float jumpTime, jumpCD;
    [Tooltip("Seconds between picking a jump (the target is stored then) and leaving the ground. 0 jumps at once; raise it to give the player a tell.")]
    [SerializeField] float windUpTime = 0f;

    readonly int landingAnim = Animator.StringToHash("SlimeLanding"),
                 bounceAnim = Animator.StringToHash("SlimeBounce");

    float curJumpTime, curJumpCD, windUpTimer;
    bool landing;
    SlimeState slimeState;

    Vector2 targetPos;

    protected override int IdleAnim => Animator.StringToHash("SlimeIdle");

    new void Start()
    {
        base.Start();

        curJumpCD = 0;
        curJumpTime = 0;
        slimeState = SlimeState.Idle;

        targetPos = Vector2.zero;
    }

    void Update()
    {
        if (IsStaggered) return;
        SearchTarget(transform.position, detectDistance);

        switch (slimeState)
        {
            case SlimeState.Idle:
                if (curJumpCD > 0)
                {
                    curJumpCD -= Time.deltaTime;
                    break;
                }
                if (!target) break;
                BeginWindUp();
                break;
            case SlimeState.WindingUp:
                windUpTimer -= Time.deltaTime;
                if (windUpTimer <= 0) ExecuteJump();
                break;
            case SlimeState.Executing:
                if (landing) break;   // waiting for the landing animation's OnLanding
                curJumpTime -= Time.deltaTime;
                MovementToPosition(targetPos);
                if (curJumpTime < 0 || !target || Vector3.Distance(targetPos, transform.position) < 1.75f)
                {
                    landing = true;
                    animator.CrossFade(landingAnim, 0, 0);
                }
                break;
        }
    }

    /// <summary>Stores where to jump; the jump starts when the wind-up time is up.</summary>
    void BeginWindUp()
    {
        targetPos = target.position;
        windUpTimer = windUpTime;
        slimeState = SlimeState.WindingUp;
        if (windUpTime <= 0) ExecuteJump();
    }

    void ExecuteJump()
    {
        animator.CrossFade(bounceAnim, 0, 0);
        movementScript.SetMobile();
        health.SetInvincibility(true);
        MovementToPosition(targetPos);
        curJumpTime = jumpTime;
        landing = false;
        slimeState = SlimeState.Executing;
    }

    // Animation event (SlimeLanding, through EventTrigger): the landing impact, which ends the attack.
    public void OnLanding()
    {
        if (IsStaggered) return;
        ResetToIdle(jumpCD);

        if (!target) return;
        if (Vector2.Distance(target.position, transform.position) > 1) return;
        DealDamage(target.gameObject, new DamageInfo(attack, attackElement, transform.position) { Knockback = knockback });
    }

    void ResetToIdle(float cooldown)
    {
        movementScript.SetImmobile();
        health.SetInvincibility(false);
        slimeState = SlimeState.Idle;
        landing = false;
        animator.CrossFade(IdleAnim, 0, 0);
        curJumpCD = cooldown;
    }

    public override void OnStaggerEnd()
    {
        base.OnStaggerEnd();
        ResetToIdle(0);
    }

    /// <summary>A stun cuts off the landing animation, so it would never call OnLanding: start over from Idle.</summary>
    protected override void OnStunChanged(bool stunned)
    {
        if (stunned) health.SetInvincibility(false);
        else ResetToIdle(0);
    }

    enum SlimeState { Idle, WindingUp, Executing }
}
