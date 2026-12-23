using UnityEngine;

public abstract class Enemy : Being
{
    [SerializeField] protected int attack, detectDistance, knockback;
    [SerializeField] float staggerDefenseMultiplier = 0.5f;
    [Tooltip("Seconds between HP reaching 0 and the enemy being removed, so its health bar is seen to empty first.")]
    [SerializeField] float deathDelay = 0.3f;
    [Tooltip("Bosses resist Infect (blinded and weakened instead) and Reroute keeps more of their damage.")]
    [SerializeField] bool isBoss;
    [Tooltip("Share of the detection range kept while Blinded.")]
    [SerializeField] float blindedDetectionMultiplier = 0.3f;
    [SerializeField] Transform barTarget;
    [Tooltip("Element of this enemy's main attack. Empty = untyped.")]
    [SerializeField] protected ElementSO attackElement;
    [Tooltip("Channel to the scene's status bar pool (ScriptableObjects/Events/StatusBarChannel). Bosses don't use it.")]
    [SerializeField] StatusBarChannelSO statusBarChannel;

    protected Transform target;
    protected Health health;
    protected Stagger stagger;
    protected DebuffManager debuffManager;
    protected Movement movementScript;
    protected Animator animator;

    protected abstract int IdleAnim { get; }

    bool staggered;

    /// <summary>True while staggered or stunned: subclasses skip their behaviour while this is true.</summary>
    public bool IsStaggered => staggered || IsStunned || IsDying;
    /// <summary>HP hit 0: frozen while the health bar drains, then removed (Health.DeathDelay).</summary>
    public bool IsDying { get; private set; }
    public bool IsBoss => isBoss;
    /// <summary>
    /// True while winding up an attack (Ionize deals bonus damage). Set by subclasses with SetChargingAttack
    /// around their windups; false by default.
    /// </summary>
    public bool IsChargingAttack { get; private set; }
    protected void SetChargingAttack(bool charging) => IsChargingAttack = charging;
    public bool IsStunned => debuffManager && debuffManager.IsStunned;
    /// <summary>Infected enemies fight for the player: they target other enemies and the player's skills skip them.</summary>
    public bool IsInfected => debuffManager && debuffManager.Has(ControlEffect.Infected);

    int oldDefense;

    StatusBar statusBar;

    // Start is called before the first frame update
    protected void Start()
    {
        BeingType = BeingType.Hostile;

        stagger = GetComponent<Stagger>();
        debuffManager = GetComponent<DebuffManager>();
        health = GetComponent<Health>();
        movementScript = GetComponent<Movement>();
        animator = GetComponent<Animator>();

        if (!barTarget) barTarget = transform;   // prefabs without a bar anchor get the bar on themselves
        // Bosses show their health on the big BossHealthBar (BossSpawner) instead of a bar over their head.
        if (!isBoss && statusBarChannel) statusBar = statusBarChannel.Retrieve(new StatusBarRequest
        {
            Target = barTarget, Health = health, Stagger = stagger, Debuffs = debuffManager, Mode = StatusBarMode.Moving
        });
        health.DeathDelay = deathDelay;
        health.Dying += OnDying;
        if (debuffManager) debuffManager.ControlChanged += OnControlChanged;
    }

    protected void OnDestroy()
    {
        if (debuffManager) debuffManager.ControlChanged -= OnControlChanged;
        if (health) health.Dying -= OnDying;
    }

    /// <summary>The killing hit: stop acting and moving, and stop being a target, while the health bar empties.</summary>
    void OnDying()
    {
        IsDying = true;
        StopAllCoroutines();
        if (animator) animator.CrossFade(IdleAnim, 0, 0);
        if (movementScript)
        {
            movementScript.SetMovement(Vector2.zero);
            movementScript.AddLock();
        }
        foreach (Collider2D col in GetComponentsInChildren<Collider2D>()) col.enabled = false;
        enabled = false;   // the enemy's own Update (its AI) stops here
    }

    void OnControlChanged(ControlEffect effect, bool active)
    {
        switch (effect)
        {
            case ControlEffect.Stunned:
                if (active)
                {
                    StopAllCoroutines();
                    if (animator) animator.CrossFade(IdleAnim, 0, 0);
                }
                OnStunChanged(active);
                break;
            case ControlEffect.Infected:
                BeingType = active ? BeingType.Friendly : BeingType.Hostile;
                target = null;   // pick a new side's target
                break;
        }
    }

    // Update is called once per frame
    void Update()
    {

    }

    /// <summary>
    /// Finds this enemy's target within radius: the player, unless the player is Invisible.
    /// An Infected enemy targets the closest other enemy that isn't infected.
    /// </summary>
    protected Transform FindPlayer(Vector2 detectPoint, int radius)
    {
        float range = radius * DetectionMultiplier;
        Transform best = null;
        float bestDistance = float.MaxValue;

        foreach (Collider2D col in Physics2D.OverlapCircleAll(detectPoint, range))
        {
            if (!IsValidTarget(col.transform)) continue;
            if (!IsInfected) return col.transform;

            float distance = ((Vector2)col.transform.position - detectPoint).sqrMagnitude;
            if (distance >= bestDistance) continue;
            bestDistance = distance;
            best = col.transform;
        }
        return best;
    }

    protected void SearchTarget(Vector2 detectPoint, int radius)
    {
        if (target && IsValidTarget(target) && Vector2.Distance(target.position, transform.position) <= detectDistance * DetectionMultiplier) return;
        target = FindPlayer(detectPoint, radius);
    }

    float DetectionMultiplier => debuffManager && debuffManager.Has(ControlEffect.Blinded) ? blindedDetectionMultiplier : 1;

    bool IsValidTarget(Transform candidate)
    {
        if (!candidate || candidate == transform) return false;

        if (IsInfected)
        {
            Enemy other = candidate.GetComponent<Enemy>();
            return other && !other.IsInfected;
        }

        if (!candidate.TryGetComponent(out Player player)) return false;
        return !(candidate.TryGetComponent(out DebuffManager playerDebuffs) && playerDebuffs.Has(ControlEffect.Invisible));
    }

    protected void MovementToTarget()
    {
        if (!target) return;
        MovementToPosition(target.position);
    }

    protected void MovementToPosition(Vector3 targetPosition)
    {
        movementScript.SetMovementDirection(targetPosition - transform.position);
    }

    protected void Movement(Vector3 movement)
    {
        if (IsStaggered) return;
        movementScript.SetMovement(movement);
    }

    protected void SetInvincibility(bool isInvincible)
    {
        health.SetInvincibility(isInvincible);
        stagger.SetInvincibility(isInvincible);
    }

    /// <summary>
    /// Hits <paramref name="collision"/> with one of this enemy's attacks, through its HitReceiver. Does nothing
    /// while dying or Disarmed; Weakened (DamageDealtMultiplier) scales the damage.
    /// </summary>
    protected void DealDamage(GameObject collision, DamageInfo damage)
    {
        if (!collision || IsDying) return;
        if (debuffManager && debuffManager.IsDisarmed) return;
        int amount = debuffManager ? Mathf.RoundToInt(damage.Damage * debuffManager.DamageDealtMultiplier) : damage.Damage;

        // Same entry point as the player's hits, so dash invincibility, kill detection and
        // on-hit effects (Reroute, Refract, Parry) see enemy attacks too.
        AttackData hit = new (damage.Element, damage.Origin, amount, 0, damage.Knockback, default, gameObject, damage.AttackType, isRanged: damage.IsRanged);
        HitReceiver receiver = HitReceiver.Of(collision.transform);
        if (receiver) receiver.ReceiveHit(hit);
    }

    /// <summary>
    /// Called when a Stunned debuff starts or ends (after coroutines are stopped and Idle is played on start).
    /// Enemies with an attack state machine reset it here, like they do in OnStaggerEnd.
    /// </summary>
    protected virtual void OnStunChanged(bool stunned) { }

    public virtual void OnStagger()
    {
        staggered = true;
        StopAllCoroutines();
        animator.CrossFade(IdleAnim, 0, 0);
        // A lock, not SetImmobile: knockback ending calls SetMobile, which would free a staggered enemy early.
        movementScript.SetMovement(Vector2.zero);
        movementScript.AddLock();
        oldDefense = health.Defense;
        health.SetInvincibility(false);
        health.SetDefense(Mathf.RoundToInt(oldDefense * staggerDefenseMultiplier));
    }

    public virtual void OnStaggerEnd()
    {
        staggered = false;
        movementScript.RemoveLock();
        health.SetDefense(oldDefense);
    }

    public void OnDeath()
    {
        if (statusBar && statusBarChannel) statusBarChannel.Return(statusBar);
        Destroy(gameObject);
    }
}
