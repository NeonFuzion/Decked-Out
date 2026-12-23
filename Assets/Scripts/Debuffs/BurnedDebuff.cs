using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Burned")]
public class BurnedDebuff : Debuff
{
    [SerializeField] float tickSpeed = 1;
    [Tooltip("Element of each tick's damage (colours the numbers). Empty = untyped.")]
    [SerializeField] ElementSO damageElement;
    float TickSpeed => tickSpeed;

    /// <summary>Disruption: each tick burns harder.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength *= potency;

    public override IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(TickSpeed);
            manager.HealthScript.TakeDamage(Mathf.RoundToInt(strength), damageElement, manager.transform.position - Vector3.down);
        }
    }
}
