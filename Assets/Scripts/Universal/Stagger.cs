using System.Collections;
using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Health))]
public class Stagger : MonoBehaviour
{
    [SerializeField] int maxStaggerPoints = 100, staggerDamage = 10;
    [SerializeField] float stunDuration = 2f, staggerMultiplier = 1;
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

    public void TakeStagger(int amount, Vector2 attackOrigin)
    {
        if (isInvincible) return;
        if (isStaggered || amount <= 0) return;

        currentStaggerPoints -= Mathf.RoundToInt(amount * staggerMultiplier);

        if (currentStaggerPoints <= 0)
        {
            currentStaggerPoints = 0;
            StartCoroutine(ApplyStagger(attackOrigin));
        }

        onStaggerDamageTaken?.Invoke((float)currentStaggerPoints / maxStaggerPoints);
    }

    IEnumerator ApplyStagger(Vector2 attackOrigin)
    {
        isStaggered = true;

        Enemy enemy = GetComponent<Enemy>();
        enemy.OnStagger();

        if (health) health.TakeDamage(staggerDamage, Element.Physical, attackOrigin);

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
