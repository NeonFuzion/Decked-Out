using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Dampened")]
public class DampenedDebuff : Debuff
{
    public override object Apply(float strength, DebuffManager manager)
    {
        float change = manager.ElementApplicationMultiplier * strength;
        manager.ElementApplicationMultiplier -= change;
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        manager.ElementApplicationMultiplier += (float)state;
    }
}
