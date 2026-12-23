using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Health))]
public class Stagger : MonoBehaviour
{
    [SerializeField] int maxStaggerPoints = 100, staggerDamage = 10;
    [SerializeField] float stunDuration = 2f, staggerMultiplier = 1;
    [Tooltip("Seconds between the bar emptying and the stun starting, so the player sees the bar hit 0 first.")]
    [SerializeField] float breakDelay = 0.3f;
    [SerializeField] Animator animator;
    [SerializeField] UnityEvent<float> onStaggerDamageTaken, onStaggered;

    int currentStaggerPoints;
    bool isStaggered, isInvincible;

    Health health;

    public float StaggerMultiplier => staggerMultiplier;

    void Start()
    {
        isStaggered = false;
        currentStaggerPoints = maxStaggerPoints;
        
        health = GetComponent<Health>();
    }

    /// <param name="attacker">Who dealt the stagger. If this hit breaks the bar, the break hit's damage is scaled by
    /// their Stagger Multiplier. Null (status ticks like Electrocuted) counts as the player, who inflicts those.</param>
    public void TakeStagger(int amount, Vector2 attackOrigin, GameObject attacker = null)
    {
        if (isInvincible) return;
        if (isStaggered || amount <= 0) return;

        currentStaggerPoints -= Mathf.RoundToInt(amount * staggerMultiplier);

        if (currentStaggerPoints <= 0)
        {
            currentStaggerPoints = 0;
            isStaggered = true;   // no more stagger damage while the bar drains
        }

        // Bar first: it starts draining now, and the stun waits breakDelay for it to reach 0.
        onStaggerDamageTaken?.Invoke((float)currentStaggerPoints / maxStaggerPoints);
        if (currentStaggerPoints == 0) StartCoroutine(ApplyStagger(attackOrigin, attacker));
    }

    IEnumerator ApplyStagger(Vector2 attackOrigin, GameObject attacker)
    {
        // Read now: the attacker may be gone by the time the bar has drained.
        float multiplier = attacker ? Player.StaggerMultiplierOf(attacker)
            : Player.Current ? Player.Current.StaggerMultiplier : 1;
        isStaggered = true;
        if (breakDelay > 0) yield return new WaitForSeconds(breakDelay);

        Enemy enemy = GetComponent<Enemy>();
        if (health && health.IsDead) yield break;   // died while the bar drained
        enemy.OnStagger();

        if (health) health.TakeDamage(Mathf.RoundToInt(staggerDamage * multiplier), null, attackOrigin);   // the break hit is untyped

        onStaggered?.Invoke(stunDuration);

        animator.CrossFade("StaggerEffect", 0, 0);
        yield return new WaitForSeconds(stunDuration);

        currentStaggerPoints = maxStaggerPoints;
        isStaggered = false;
        enemy.OnStaggerEnd();

        animator.CrossFade("HideEffect", 0, 0);
    }

    public void Initialize(UnityAction<float> onStaggerDamageTakenListener, UnityAction<float> onStaggeredListener)
    {
        onStaggerDamageTaken?.AddListener(onStaggerDamageTakenListener);
        onStaggered?.AddListener(onStaggeredListener);
    }

    public void Uninitialize()
    {
        onStaggerDamageTaken?.RemoveAllListeners();
        onStaggered?.RemoveAllListeners();
    }

    public void SetInvincibility(bool isInvincible)
    {
        this.isInvincible = isInvincible;
    }

    public void SetStaggerMultiplier(float staggerMultiplier)
    {
        this.staggerMultiplier = staggerMultiplier;
    }
}
