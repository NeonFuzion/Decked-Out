using System.Collections;
using UnityEngine;

/// <summary>Damage over time (Acidify). Strength = damage per tick.</summary>
[CreateAssetMenu(menuName = "Debuffs/Poisoned")]
public class PoisonedDebuff : Debuff
{
    [SerializeField] float tickSpeed = 1;
    [Tooltip("Element of each tick's damage (colours the numbers). Empty = untyped.")]
    [SerializeField] ElementSO element;

    public override IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
        => DebuffCoroutine(duration, strength, 1, manager);

    /// <summary>Disruption: ticks faster (1.5 potency = 1.5x as many ticks over the same duration).</summary>
    public override IEnumerator DebuffCoroutine(float duration, float strength, float potency, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float interval = tickSpeed / Mathf.Max(potency, 0.1f);
        float endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(interval);
            if (manager.HealthScript) manager.HealthScript.TakeDamage(Mathf.RoundToInt(strength), element, manager.transform.position - Vector3.down);
        }
    }
}
