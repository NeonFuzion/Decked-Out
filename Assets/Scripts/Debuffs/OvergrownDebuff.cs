using UnityEngine;

[CreateAssetMenu(menuName = "Debuffs/Overgrown")]
public class OvergrownDebuff : Debuff
{
    /// <summary>Disruption: stagger multiplier drops further.</summary>
    public override void Disrupt(ref float duration, ref float strength, float potency) => strength = ScaleFraction(strength, potency, 0.9f);

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        float change = manager.StaggerScript.StaggerMultiplier * strength;
        manager.StaggerScript.SetStaggerMultiplier(manager.StaggerScript.StaggerMultiplier - change);
        return change;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.StaggerScript.SetStaggerMultiplier(manager.StaggerScript.StaggerMultiplier + (float)state);
    }
}
