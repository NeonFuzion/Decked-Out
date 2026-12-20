using System.Collections;
using UnityEngine;

/// <summary>Damage over time (Acidify). Strength = damage per tick.</summary>
[CreateAssetMenu(menuName = "Debuffs/Poisoned")]
public class PoisonedDebuff : Debuff
{
    [SerializeField] float tickSpeed = 1;
    [SerializeField] Element element = Element.Water;

    public override IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(tickSpeed);
            if (manager.HealthScript) manager.HealthScript.TakeDamage(Mathf.RoundToInt(strength), element, manager.transform.position - Vector3.down);
        }
    }
}
