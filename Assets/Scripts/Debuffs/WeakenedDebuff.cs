using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Weakened")]
public class WeakenedDebuff : Debuff
{
    public override object Apply(float strength, DebuffManager manager)
    {
        int change = Mathf.RoundToInt(manager.HealthScript.Defense * strength);
        manager.HealthScript.AddDefenseModifier(-change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        manager.HealthScript.AddDefenseModifier((int)state);
    }
}
