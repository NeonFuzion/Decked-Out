using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Slowed")]
public class SlowedDebuff : Debuff
{
    /// <summary>Disruption: slows more (up to 90%).</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength = ScaleFraction(strength, potency, 0.9f);

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float change = manager.MovementScript.MovementSpeed * strength;
        manager.MovementScript.IncrementSpeed(-change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.MovementScript.IncrementSpeed((float)state);
    }
}
