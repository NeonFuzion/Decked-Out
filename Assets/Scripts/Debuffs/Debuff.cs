using System.Collections;
using UnityEngine;

/// <summary>
/// A debuff definition (shared asset). Two ways to write one:
/// - A debuff that changes a value overrides Apply and Undo. DebuffManager calls Apply, waits the duration,
///   then Undo, and also calls Undo if the debuff is removed early (Frostbite, Bubble, cleanses).
/// - A debuff that ticks (Burned, Bleed) overrides DebuffCoroutine and has nothing to undo.
/// </summary>
public abstract class Debuff : ScriptableObject
{
    [SerializeField] int maxStackCount = 1;
    [SerializeField] Sprite sprite;
    public int MaxStackCount => maxStackCount;
    public Sprite Sprite => sprite;

    /// <summary>Applies one stack. Returns whatever Undo needs to reverse exactly this stack.</summary>
    public virtual object Apply(float strength, DebuffManager manager) => null;

    /// <summary>Reverses one stack, given what its Apply returned.</summary>
    public virtual void Undo(object state, DebuffManager manager) { }

    /// <summary>Runs between Apply and Undo. By default just waits the duration.</summary>
    public virtual IEnumerator DebuffCoroutine(float duration, float strength, DebuffManager manager)
    {
        yield return new WaitForSeconds(duration);
    }
}
