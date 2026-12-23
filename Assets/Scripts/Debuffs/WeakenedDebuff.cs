using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Weakened")]
public class WeakenedDebuff : Debuff
{
    /// <summary>Disruption: strips more defense.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength = ScaleFraction(strength, potency, 1f);

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        int change = Mathf.RoundToInt(manager.HealthScript.Defense * strength);
        manager.HealthScript.AddDefenseModifier(-change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.HealthScript.AddDefenseModifier((int)state);
    }
}
