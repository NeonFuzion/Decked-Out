using System.Collections;
using UnityEngine;

/// <summary>
/// Flower Spirit. State machine:
/// Idle → Sinking → Rooting → Emerging → Idle to get away from a close player (a retreat, not an attack);
/// Idle → WindingUp → Executing → Idle for the beam: WindingUp charges and stores the beam direction,
/// Executing fires the beam, then the cooldown restarts. A stagger or stun from any state returns it to Idle.
/// </summary>
public class FlowerSpirit : Enemy
{
    [SerializeField] float rootDistance = 8f;
    [SerializeField] float retreatDistance = 5f;
    [SerializeField] float retreatDistanceFloor = 2f;
    [Tooltip("The spirit only roots if the new spot is at least this far from where it stands now; otherwise it stays and fights.")]
    [SerializeField] float minRootingDistance = 3f;
    [SerializeField] float rootingSpeed = 3f;
    [SerializeField] float repositionThreshold = 0.5f;
    [SerializeField] float attackCooldown = 4f;
    [SerializeField] float beamDuration = 1.5f;
    [SerializeField] float beamDamageTickRate = 0.3f;
    [SerializeField] ParticleSystem undergroundTrail;
    [SerializeField] LineRenderer beamRenderer;

    readonly int sinkAnim = Animator.StringToHash("FlowerSinking");
    readonly int emergeAnim = Animator.StringToHash("FlowerEmerging");
    readonly int chargeAnim = Animator.StringToHash("FlowerCharging");
    readonly int firingAnim = Animator.StringToHash("FlowerFiring");

    protected override int IdleAnim => Animator.StringToHash("FlowerIdle");

    FlowerSpiritState state;
    Vector2 rootPosition, beamDirection;
    float currentCooldown;

    new void Start()
    {
        base.Start();
        state = FlowerSpiritState.Idle;
        currentCooldown = attackCooldown;
        health = GetComponent<Health>();
    }

    void Update()
    {
        SearchTarget(transform.position, detectDistance);
        if (!target || IsStaggered) return;

        switch (state)
        {
            case FlowerSpiritState.Idle:
                currentCooldown -= Time.deltaTime;

                if (Vector2.Distance(transform.position, target.position) < retreatDistance)
                {
                    bool hasSpace = CalculateRootPosition();

                    if (!hasSpace) break;
                    state = FlowerSpiritState.Sinking;
                    animator.CrossFade(sinkAnim, 0, 0);
                    break;
                }

                if (currentCooldown > 0) break;
                BeginWindUp();
                break;
        }
    }

    void FixedUpdate()
    {
        if (state != FlowerSpiritState.Rooting) return;
        Vector2 dir = (rootPosition - (Vector2)transform.position).normalized;
        movementScript.SetMovement(dir * rootingSpeed);
    }

    bool CalculateRootPosition()
    {
        Vector2 awayFromPlayer = (Vector2)(transform.position - target.position).normalized;
        RaycastHit2D raycastHit2D = Physics2D.Raycast(transform.position, awayFromPlayer, rootDistance, LayerMask.GetMask("Wall"));
        float magnitude = raycastHit2D ? Mathf.Max(Vector2.Distance(raycastHit2D.point, transform.position) - 1, 0) : rootDistance;

        if (magnitude == 0 || magnitude < retreatDistanceFloor) return false;
        Vector2 candidate = (Vector2)target.position + awayFromPlayer * magnitude;
        // Not worth tunnelling for a short hop (e.g. backed against a wall): stay put and keep attacking.
        if (Vector2.Distance(transform.position, candidate) < minRootingDistance) return false;
        rootPosition = candidate;
        return true;
    }

    void FinishSinking()
    {
        if (IsStaggered) return;
        StartCoroutine(RootSequence());
    }

    void FinishEmerging()
    {
        if (IsStaggered) return;
        state = FlowerSpiritState.Idle;
        animator.CrossFade(IdleAnim, 0, 0);
    }

    IEnumerator RootSequence()
    {
        state = FlowerSpiritState.Rooting;
        movementScript.SetMobile();
        SetInvincibility(true);
        undergroundTrail.Play();

        while (Vector2.Distance(transform.position, rootPosition) > repositionThreshold)
        {
            if (IsStaggered) break;
            yield return null;
        }

        state = FlowerSpiritState.Emerging;
        SetInvincibility(false);
        movementScript.SetImmobile();
        undergroundTrail.Stop();
        animator.CrossFade(emergeAnim, 0, 0);
    }

    /// <summary>Winding up: charges and stores the beam's direction.</summary>
    void BeginWindUp()
    {
        state = FlowerSpiritState.WindingUp;
        beamDirection = target ? ((Vector2)target.position - (Vector2)transform.position).normalized : Vector2.right;
        animator.CrossFade(chargeAnim, 0, 0);
    }

    // Animation event (FlowerCharging, last frame): end of the wind-up.
    void FinishCharging() => ExecuteAbility();

    /// <summary>Executing: fires the stored beam.</summary>
    void ExecuteAbility()
    {
        if (IsStaggered || state != FlowerSpiritState.WindingUp) return;
        StartCoroutine(BeamAttack());
    }

    IEnumerator BeamAttack()
    {
        state = FlowerSpiritState.Executing;
        animator.CrossFade(firingAnim, 0, 0);
        yield return StartCoroutine(FireBeam());

        if (IsStaggered) yield break;
        state = FlowerSpiritState.Idle;
        animator.CrossFade(IdleAnim, 0, 0);
        currentCooldown = attackCooldown;
    }

    IEnumerator FireBeam()
    {
        beamRenderer.enabled = true;
        float elapsed = 0f;
        float tickTimer = 0f;

        while (elapsed < beamDuration && !IsStaggered)
        {
            UpdateBeamVisual();
            tickTimer += Time.deltaTime;
            if (tickTimer >= beamDamageTickRate)
            {
                DealBeamDamage();
                tickTimer = 0f;
            }
            elapsed += Time.deltaTime;
            yield return null;
        }

        beamRenderer.enabled = false;
    }

    void UpdateBeamVisual()
    {
        beamRenderer.SetPosition(0, Vector3.back);
        beamRenderer.SetPosition(1, (Vector3)beamDirection * 20f + Vector3.back);
    }

    void DealBeamDamage()
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(transform.position, beamDirection);
        foreach (RaycastHit2D hit in hits)
        {
            if (!hit.collider.GetComponent<Player>()) continue;
            DealDamage(hit.collider.gameObject, DamageInfo.RangedMagic(attack, attackElement, transform.position));
            beamRenderer.SetPosition(1, hit.transform.position - transform.position + Vector3.back);
            break;
        }
    }

    /// <summary>Cuts off the beam and the tunnel (a stagger or stun stops their coroutines midway).</summary>
    void StopAbilityEffects()
    {
        if (beamRenderer) beamRenderer.enabled = false;
        if (undergroundTrail) undergroundTrail.Stop();
        SetInvincibility(false);   // Rooting is invincible; a stun underground would otherwise leave it so
    }

    void ResetToIdle()
    {
        state = FlowerSpiritState.Idle;
        currentCooldown = attackCooldown;
        movementScript.SetImmobile();
        animator.CrossFade(IdleAnim, 0, 0);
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

    protected override void OnStunChanged(bool stunned)
    {
        if (stunned) StopAbilityEffects();
        else ResetToIdle();
    }

    enum FlowerSpiritState { Idle, Sinking, Rooting, Emerging, WindingUp, Executing }
}
