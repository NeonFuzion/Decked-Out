using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class Movement : MonoBehaviour
{
    [SerializeField] float knockbackResistance = 0, movementSpeed = 5, accelerationRate = 100, decelerationRate = 100;
    [SerializeField] UnityEvent onKnockbackStarted, onKnockbackEnded;
    
    bool isActive;
    int immobileLocks;
    float speedMultiplier = 1;

    Rigidbody2D rigidbody;
    Vector2 movementInput, currentVelocity;

    public float MovementSpeed => movementSpeed;
    /// <summary>True while a stun, root or skill holds this in place (separate from knockback).</summary>
    public bool IsLocked => immobileLocks > 0;
    public float SpeedMultiplier => speedMultiplier;
    public float AccelerationRate => accelerationRate;
    public float DecelerationRate => decelerationRate;

    void Awake()
    {
        isActive = true;

        rigidbody = GetComponent<Rigidbody2D>();
    }

    void Update()
    {

    }

    void FixedUpdate()
    {
        if (!isActive) return;
        if (immobileLocks > 0)
        {
            currentVelocity = Vector2.zero;
            rigidbody.linearVelocity = Vector2.zero;
            return;
        }
        Vector2 target = movementInput * speedMultiplier;
        float xAcceleration = (movementInput.x == 0 ? decelerationRate : accelerationRate) * Time.fixedDeltaTime;
        float yAcceleration = (movementInput.y == 0 ? decelerationRate : accelerationRate) * Time.fixedDeltaTime;

        currentVelocity.x = Mathf.MoveTowards(currentVelocity.x, target.x, xAcceleration);
        currentVelocity.y = Mathf.MoveTowards(currentVelocity.y, target.y, yAcceleration);

        rigidbody.linearVelocity = currentVelocity;
    }

    IEnumerator KnockbackCoroutine(Vector2 incomingAttack, float knockback)
    {
        onKnockbackStarted?.Invoke();
        SetImmobile();
        rigidbody.AddForce(((Vector2)transform.position - incomingAttack).normalized * knockback * (1 - knockbackResistance), ForceMode2D.Impulse);
        yield return new WaitForSeconds(0.2f);
        SetMobile();
        SetMovement(Vector2.zero);
        onKnockbackEnded?.Invoke();
    }

    public void ApplyKnockback(Vector2 origin, float knockback)
    {
        if (knockbackResistance >= 1) return;
        if (!gameObject.activeInHierarchy) return;
        StopAllCoroutines();
        StartCoroutine(KnockbackCoroutine(origin, knockback));
    }

    public void SetMobile()
    {
        isActive = true;
    }

    public void SetImmobile()
    {
        isActive = false;
        rigidbody.linearVelocity = Vector2.zero;
    }

    public void SetMovementDirection(Vector2 direction)
    {
        movementInput = direction.normalized * movementSpeed;
    }

    public void SetMovement(Vector2 movement)
    {
        movementInput = movement;
    }

    /// <summary>
    /// Holds this in place until a matching RemoveLock. Locks stack (a stun and a root can overlap),
    /// and knockback ending doesn't clear them, unlike SetMobile.
    /// </summary>
    public void AddLock() => immobileLocks++;

    public void RemoveLock() => immobileLocks = Mathf.Max(immobileLocks - 1, 0);

    /// <summary>Scales movement speed without touching the base value (move speed buffs). 1 = normal.</summary>
    public void SetSpeedMultiplier(float multiplier)
    {
        speedMultiplier = Mathf.Max(multiplier, 0);
    }

    public void SetSpeed(float movementSpeed)
    {
        this.movementSpeed = Mathf.Max(movementSpeed, 0);
    }

    public void IncrementSpeed(float movementSpeedDelta)
    {
        movementSpeed += Mathf.Max(movementSpeedDelta, -movementSpeed);
    }

    public void SetAcceleration(float accelerationRate)
    {
        this.accelerationRate = Mathf.Max(accelerationRate, 0);
    }

    public void IncrementAcceleration(float accelerationRateDelta)
    {
        accelerationRate += Mathf.Max(accelerationRateDelta, -accelerationRate);
    }

    public void SetDeceleration(float decelerationRate)
    {
        this.decelerationRate = Mathf.Max(decelerationRate, 0);
    }

    public void IncrementDeceleration(float decelerationRateDelta)
    {
        decelerationRate += Mathf.Max(decelerationRateDelta, -decelerationRate);
    }
}
