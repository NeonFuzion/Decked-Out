using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Dampened")]
public class DampenedDebuff : Debuff
{
    /// <summary>Disruption: elements apply even less.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength = ScaleFraction(strength, potency, 0.9f);

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float change = manager.ElementApplicationMultiplier * strength;
        manager.ElementApplicationMultiplier -= change;
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.ElementApplicationMultiplier += (float)state;
    }
}
