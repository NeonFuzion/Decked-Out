using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Crippled")]
public class CrippledDebuff : Debuff
{
    /// <summary>Disruption: cuts healing more.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength = ScaleFraction(strength, potency, 1f);

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float change = manager.HealthScript.HealingMultiplier * strength;
        manager.HealthScript.SetHealingMultiplier(manager.HealthScript.HealingMultiplier - change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.HealthScript.SetHealingMultiplier(manager.HealthScript.HealingMultiplier + (float)state);
    }
}
