using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Electrocuted")]
public class ElectrocutedDebuff : Debuff
{
    [SerializeField] float tickSpeed = 1;
    float TickSpeed => tickSpeed;

    /// <summary>Disruption: each jolt staggers more.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength *= potency;

    public override IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float endTime = Time.time + duration;
        while (Time.time < endTime)
        {
            yield return new WaitForSeconds(TickSpeed);
            manager.StaggerScript.TakeStagger(Mathf.RoundToInt(strength), manager.transform.position - Vector3.down);
        }
    }
}
