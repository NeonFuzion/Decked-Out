using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Crippled")]
public class CrippledDebuff : Debuff
{
    public override object Apply(float strength, DebuffManager manager)
    {
        float change = manager.HealthScript.HealingMultiplier * strength;
        manager.HealthScript.SetHealingMultiplier(manager.HealthScript.HealingMultiplier - change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        manager.HealthScript.SetHealingMultiplier(manager.HealthScript.HealingMultiplier + (float)state);
    }
}
