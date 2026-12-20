using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Burned")]
public class BurnedDebuff : Debuff
{
    [SerializeField] float tickSpeed = 1;
    float TickSpeed => tickSpeed;

    public override IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(TickSpeed);
            manager.HealthScript.TakeDamage(Mathf.RoundToInt(strength), Element.Fire, manager.transform.position - Vector3.down);
        }
    }
}
