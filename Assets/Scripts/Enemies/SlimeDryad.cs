using System.Collections;
using UnityEngine;

/// <summary>
/// Slime Dryad (boss). State machine: Idle → WindingUp → Executing → Idle.
/// Idle rolls one of three abilities each frame (Leap, Pound or Leech, when their conditions hold);
/// WindingUp stores the choice (and, for Leap, where to land) while its wind-up animation plays;
/// the animation's last event calls ExecuteAbility, which runs the stored ability; it ends in FinishAbility.
/// A stagger or stun from any state returns it to Idle.
/// </summary>
public class SlimeDryad : Enemy
{
    [Header("Transforms")]
    [SerializeField] Transform rightHand;
    [SerializeField] Transform leftHand;

    [Header("Pound")]
    [SerializeField] float poundRange = 2.5f;

    [Header("Leap")]
    [SerializeField] float leapDuration = 0.6f;
    [SerializeField] float leapLandingDistance = 1.75f;
    [SerializeField] float leapImpactRange = 2.5f;
    [SerializeField] float leapKnockbackMultiplier = 1.75f;

    [Header("Leech")]
    [SerializeField] float leechRange = 4f;
    [SerializeField] float leechCooldown = 6f;
    [SerializeField] float leechDamageMultiplier = 0.5f;
    [Tooltip("Element of the Leech stab (Leap and Pound use Attack Element).")]
    [SerializeField] ElementSO leechElement;
    [SerializeField] float leechHealDuration = 3f;
    [SerializeField] float leechHealTickRate = 0.5f;
    [SerializeField] int leechHealPerTick = 5;

    [Header("Effects")]
    [SerializeField] ParticleSystem slamParticles;
    [SerializeField] ParticleSystem leechingParticles;

    readonly int leapAnim = Animator.StringToHash("SlimeDryadLeap");
    readonly int leapLandAnim = Animator.StringToHash("SlimeDryadLand");
    readonly int poundAnim = Animator.StringToHash("SlimeDryadSlam");
    readonly int leechWindUpAnim = Animator.StringToHash("SlimeDryadLeechWindUp");
    readonly int leechEndAnim = Animator.StringToHash("SlimeDryadLeechEnd");

    protected override int IdleAnim => Animator.StringToHash("SlimeDryadIdle");

    SlimeDryadState state;
    SlimeDryadAbility pendingAbility;
    Vector2 leapTargetPos;
    bool isAiming, landing;
    float leapTimer, leechCooldownTimer;

    new void Start()
    {
        base.Start();
        state = SlimeDryadState.Idle;
        leechCooldownTimer = 0;
    }

    void Update()
    {
        SearchTarget(transform.position, detectDistance);
        if (IsStaggered) return;

        switch (state)
        {
            case SlimeDryadState.Idle:
                UpdateIdle();
                break;
            case SlimeDryadState.WindingUp:
                UpdateWindUp();
                break;
            case SlimeDryadState.Executing:
                if (pendingAbility == SlimeDryadAbility.Leap) UpdateLeap();
                break;
        }
    }

    // ── Idle ─────────────────────────────────────────────

    void UpdateIdle()
    {
        if (!target)
        {
            movementScript.SetMovement(Vector2.zero);
            return;
        }

        transform.localScale = new(Mathf.Sign(transform.position.x - target.position.x), 1);
        leechCooldownTimer -= Time.deltaTime;

        float distToPlayer = Vector2.Distance(transform.position, target.position);

        switch (Random.Range(0, 3))
        {
            case 0:
                if (leechCooldownTimer <= 0 && distToPlayer <= leechRange) BeginWindUp(SlimeDryadAbility.Leech);
                break;
            case 1:
                if (distToPlayer > poundRange) BeginWindUp(SlimeDryadAbility.Leap);
                break;
            case 2:
                BeginWindUp(SlimeDryadAbility.Pound);
                break;
        }
    }

    // ── Winding up ───────────────────────────────────────

    /// <summary>Stores the chosen ability (and the Leap's landing spot) and plays its wind-up.</summary>
    void BeginWindUp(SlimeDryadAbility ability)
    {
        pendingAbility = ability;
        state = SlimeDryadState.WindingUp;
        movementScript.SetMovement(Vector2.zero);

        switch (ability)
        {
            case SlimeDryadAbility.Leap:
                leapTargetPos = target.position;
                SetInvincibility(true);
                animator.CrossFade(leapAnim, 0, 0);
                break;
            case SlimeDryadAbility.Pound:
                animator.CrossFade(leapAnim, 0, 0);   // the pound shares the leap's crouch
                break;
            case SlimeDryadAbility.Leech:
                isAiming = true;
                animator.CrossFade(leechWindUpAnim, 0, 0);
                break;
        }
    }

    /// <summary>The leech wind-up keeps its stabbing hand on the player until EndLeechWindup.</summary>
    void UpdateWindUp()
    {
        if (pendingAbility != SlimeDryadAbility.Leech || !isAiming || !target) return;
        rightHand.up = target.position - transform.position;
    }

    // Animation event (SlimeDryadLeap, last frame): end of the leap/pound wind-up.
    void OnLeapClimax() => ExecuteAbility();

    // Animation event (SlimeDryadLeechWindUp): the hand stops tracking just before the stab.
    void EndLeechWindup() => isAiming = false;

    // ── Executing ────────────────────────────────────────

    /// <summary>Animation event at the end of every wind-up: runs the stored ability.</summary>
    public void ExecuteAbility()
    {
        if (IsStaggered || state != SlimeDryadState.WindingUp) return;
        state = SlimeDryadState.Executing;

        switch (pendingAbility)
        {
            case SlimeDryadAbility.Leap:
                landing = false;
                leapTimer = leapDuration;
                movementScript.SetMobile();   // airborne: UpdateLeap flies it to the stored spot
                break;
            case SlimeDryadAbility.Pound:
                animator.CrossFade(poundAnim, 0, 0);
                break;
            case SlimeDryadAbility.Leech:
                isAiming = false;
                LeechStab();
                break;
        }
    }

    void UpdateLeap()
    {
        if (landing) return;
        leapTimer -= Time.deltaTime;
        MovementToPosition(leapTargetPos);

        if (leapTimer >= 0 && target && Vector2.Distance(leapTargetPos, transform.position) >= leapLandingDistance) return;
        landing = true;
        movementScript.SetImmobile();
        animator.CrossFade(leapLandAnim, 0, 0);
    }

    // Animation event (SlimeDryadLand): the landing impact.
    public void OnLeapLanding()
    {
        if (IsStaggered) return;
        SetInvincibility(false);
        slamParticles.Play();

        if (!target) return;
        if (Vector2.Distance(target.position, transform.position) > leapImpactRange) return;
        DealDamage(target.gameObject, new DamageInfo(attack, attackElement, transform.position) { Knockback = Mathf.RoundToInt(knockback * leapKnockbackMultiplier) });
    }

    // Animation event (SlimeDryadLand, last frame).
    void OnLeapEnd() => FinishAbility();

    // Animation event (SlimeDryadSlam): the pound's impact frame.
    public void PoundHit()
    {
        if (IsStaggered || !target) return;
        slamParticles.Play();
        if (Vector2.Distance(transform.position, target.position) > poundRange) return;
        DealDamage(target.gameObject, new DamageInfo(attack, attackElement, transform.position) { Knockback = knockback });
    }

    /// <summary>The leech's stab: damages the player in range, then heals over time and plays LeechEnd.</summary>
    void LeechStab()
    {
        if (target && Vector2.Distance(transform.position, target.position) <= leechRange)
        {
            int damage = Mathf.RoundToInt(attack * leechDamageMultiplier);
            DealDamage(target.gameObject, new DamageInfo(damage, leechElement, transform.position) { Knockback = knockback });
        }
        StartCoroutine(LeechHealChannel());
    }

    IEnumerator LeechHealChannel()
    {
        leechingParticles.Play();
        float elapsed = 0f;
        float tickTimer = 0f;

        while (elapsed < leechHealDuration)
        {
            tickTimer += Time.deltaTime;
            if (tickTimer >= leechHealTickRate)
            {
                health.Heal(leechHealPerTick);
                tickTimer = 0f;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        leechingParticles.Stop();
        animator.CrossFade(leechEndAnim, 0, 0);
    }

    /// <summary>Animation event at the end of every ability (Slam, LeechEnd, and via OnLeapEnd the landing): back to Idle.</summary>
    public void FinishAbility()
    {
        animator.CrossFade(IdleAnim, 0, 0);

        if (IsStaggered) return;
        if (pendingAbility == SlimeDryadAbility.Leech) leechCooldownTimer = leechCooldown;
        ResetToIdle();
    }

    // ── Interrupts ───────────────────────────────────────

    void ResetToIdle()
    {
        state = SlimeDryadState.Idle;
        landing = false;
        isAiming = false;
        movementScript.SetMobile();
        movementScript.SetMovement(Vector2.zero);
    }

    void StopAbilityEffects()
    {
        SetInvincibility(false);
        if (leechingParticles) leechingParticles.Stop();
        isAiming = false;
    }

    public override void OnStagger()
    {
        base.OnStagger();
        StopAbilityEffects();
    }

    public override void OnStaggerEnd()
    {
        base.OnStaggerEnd();
        ResetToIdle();
    }

    /// <summary>A stun cuts off the wind-up's or ability's animation events, so start over from Idle when it ends.</summary>
    protected override void OnStunChanged(bool stunned)
    {
        if (stunned) StopAbilityEffects();
        else ResetToIdle();
    }

    enum SlimeDryadAbility { Pound, Leech, Leap }
    enum SlimeDryadState { Idle, WindingUp, Executing }
}
