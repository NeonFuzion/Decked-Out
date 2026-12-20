using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Slowed")]
public class SlowedDebuff : Debuff
{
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
