using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Slowed")]
public class SlowedDebuff : Debuff
{
    public override object Apply(float strength, DebuffManager manager)
    {
        float change = manager.MovementScript.MovementSpeed * strength;
        manager.MovementScript.IncrementSpeed(-change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        manager.MovementScript.IncrementSpeed((float)state);
    }
}
