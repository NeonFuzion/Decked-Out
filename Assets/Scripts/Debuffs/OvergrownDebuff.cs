using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Overgrown")]
public class OvergrownDebuff : Debuff
{
    public override object Apply(float strength, DebuffManager manager)
    {
        float change = manager.StaggerScript.StaggerMultiplier * strength;
        manager.StaggerScript.SetStaggerMultiplier(manager.StaggerScript.StaggerMultiplier - change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        manager.StaggerScript.SetStaggerMultiplier(manager.StaggerScript.StaggerMultiplier + (float)state);
    }
}
