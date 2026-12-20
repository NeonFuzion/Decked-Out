using UnityEngine;

/// <summary>
/// A debuff that switches a control state on for its duration: Stunned, Immobilized, Disarmed,
/// Blinded, Invisible or Infected. One class, one asset per effect.
/// Strength is unused.
/// </summary>
[CreateAssetMenu(menuName = "Debuffs/Control")]
public class ControlDebuff : Debuff
{
    [SerializeField] ControlEffect effect;

    public ControlEffect Effect => effect;

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.AddControl(effect);
        return null;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.RemoveControl(effect);
    }
}
