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

    /// <summary>
    /// Runs between Apply and Undo, with the inflictor's disruption potency (1 = none). Override this instead of
    /// the overload above when potency changes how the debuff ticks (Poisoned ticks faster).
    /// </summary>
    public virtual IEnumerator DebuffCoroutine(float duration, float strength, float potency, DebuffManager manager)
        => DebuffCoroutine(duration, strength, manager);

    /// <summary>
    /// Disruption Affinity: strengthens one stack before it starts, given the inflictor's potency (1 = no change,
    /// 1.5 = 50% stronger). Each elemental status overrides this its own way (Burned hits harder, Bleed lasts
    /// longer, Slowed slows more). Non-elemental debuffs (control, damage modifiers) leave it as is.
    /// </summary>
    public virtual void Disrupt(ref float duration, ref float strength, float potency) { }

    /// <summary>Scales a 0..1 fraction by potency, kept below <paramref name="cap"/> (a slow can't pass 100%).</summary>
    protected static float ScaleFraction(float strength, float potency, float cap) => Mathf.Min(strength * potency, Mathf.Max(cap, strength));
}
