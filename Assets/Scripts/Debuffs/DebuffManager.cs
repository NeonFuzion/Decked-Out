using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Runs debuffs on a Being (enemies, and the player once it has one: Player adds it at runtime).
/// Also keeps the state that control and damage debuffs switch on, so other scripts can ask
/// "is this stunned / disarmed / invisible?" and HitReceiver can scale incoming damage.
/// </summary>
public class DebuffManager : MonoBehaviour, IHitModifier
{
    [SerializeField] float elementApplicationMultiplier = 1;
    [SerializeField] Debuff burnedDefinition, electrocutedDefinition, dampenedDefinition, overgrownDefinition, bleedDefinition;
    [SerializeField] Movement movementScript;
    [SerializeField] Health healthScript;
    [SerializeField] Stagger staggerScript;
    [SerializeField] UnityEvent<Debuff, int> onDebuffsUpdated;

    Dictionary<Debuff, int> stackCounts;
    readonly Dictionary<ControlEffect, int> controls = new ();
    readonly Dictionary<DamageModifier, float> damageModifiers = new ();

    /// <summary>Raised when a control effect starts (true) or fully ends (false).</summary>
    public event Action<ControlEffect, bool> ControlChanged;

    public Movement MovementScript => movementScript;
    public Health HealthScript => healthScript;
    public Stagger StaggerScript => staggerScript;
    public float ElementApplicationMultiplier { get => elementApplicationMultiplier; set => elementApplicationMultiplier = value; }

    void Awake()
    {
        stackCounts = new ();
        // Fall back to this object's own components when the Inspector fields are empty (always so when added at runtime).
        if (!movementScript) movementScript = GetComponent<Movement>();
        if (!healthScript) healthScript = GetComponent<Health>();
        if (!staggerScript) staggerScript = GetComponent<Stagger>();
    }

    // ---- Control effects (Stunned, Immobilized, Disarmed, Blinded, Invisible, Infected) ----

    public bool Has(ControlEffect effect) => controls.TryGetValue(effect, out int count) && count > 0;

    /// <summary>Starts a control effect. Overlapping sources stack; each AddControl needs one RemoveControl.</summary>
    public void AddControl(ControlEffect effect)
    {
        controls.TryGetValue(effect, out int count);
        controls[effect] = count + 1;
        if (effect == ControlEffect.Stunned || effect == ControlEffect.Immobilized) { if (movementScript) movementScript.AddLock(); }
        if (count == 0) ControlChanged?.Invoke(effect, true);
    }

    public void RemoveControl(ControlEffect effect)
    {
        if (!controls.TryGetValue(effect, out int count) || count <= 0) return;
        controls[effect] = count - 1;
        if (effect == ControlEffect.Stunned || effect == ControlEffect.Immobilized) { if (movementScript) movementScript.RemoveLock(); }
        if (count == 1) ControlChanged?.Invoke(effect, false);
    }

    /// <summary>Can't move, attack or use skills.</summary>
    public bool IsStunned => Has(ControlEffect.Stunned);
    /// <summary>Can't attack.</summary>
    public bool IsDisarmed => Has(ControlEffect.Disarmed) || IsStunned;

    // ---- Damage modifiers (DamageDown, Vulnerable, MagicDefenseDown, PhysicalDefenseDown) ----

    /// <summary>Adds to a damage modifier: 0.3 = +30% (Vulnerable takes 30% more) or -30% when negative.</summary>
    public void AddDamageModifier(DamageModifier modifier, float amount)
    {
        damageModifiers.TryGetValue(modifier, out float current);
        damageModifiers[modifier] = current + amount;
    }

    public float GetDamageModifier(DamageModifier modifier) => damageModifiers.TryGetValue(modifier, out float value) ? value : 0;

    /// <summary>Multiplier for damage this deals (DamageDown lowers it).</summary>
    public float DamageDealtMultiplier => Mathf.Max(1 - GetDamageModifier(DamageModifier.DamageDealtDown), 0);

    /// <summary>Vulnerable and defense-down debuffs raise the damage of incoming hits.</summary>
    public bool ModifyIncoming(ref AttackData data)
    {
        float multiplier = 1 + GetDamageModifier(DamageModifier.DamageTakenUp);
        multiplier += GetDamageModifier(data.AttackType == AttackType.Magic ? DamageModifier.MagicDefenseDown : DamageModifier.PhysicalDefenseDown);
        if (Mathf.Approximately(multiplier, 1)) return true;
        data = data.WithDamage(Mathf.RoundToInt(data.Damage * Mathf.Max(multiplier, 0)));
        return true;
    }

    class RunningDebuff { public Coroutine routine; public object state; public float strength, endTime, potency = 1; }
    readonly Dictionary<Debuff, List<RunningDebuff>> running = new ();

    IEnumerator DebuffCoroutine(Debuff debuff, float duration, float strength, RunningDebuff entry)
    {
        if (debuff is null) throw new System.ArgumentNullException(nameof(debuff));
        if (entry is null) throw new System.ArgumentNullException(nameof(entry));
        // The stack was already counted in InflictDebuff; just report it.
        onDebuffsUpdated?.Invoke(debuff, stackCounts[debuff]);
        entry.state = debuff.Apply(strength, this);
        yield return debuff.DebuffCoroutine(duration, strength, entry.potency, this);
        debuff.Undo(entry.state, this);

        if (running.TryGetValue(debuff, out List<RunningDebuff> list)) list.Remove(entry);
        if (!stackCounts.ContainsKey(debuff)) yield break;
        onDebuffsUpdated?.Invoke(debuff, --stackCounts[debuff]);

        if (stackCounts[debuff] > 0) yield break;
        stackCounts.Remove(debuff);
        running.Remove(debuff);
    }

    public void Initialize(UnityAction<Debuff, int> onDebuffUpdatedListener)
    {
        onDebuffsUpdated?.AddListener(onDebuffUpdatedListener);
    }

    public void Uninitialize()
    {
        onDebuffsUpdated?.RemoveAllListeners();
    }

    /// <summary>Removes one listener added with Initialize, leaving any others (a boss bar, say) in place.</summary>
    public void Uninitialize(UnityAction<Debuff, int> onDebuffUpdatedListener)
    {
        if (onDebuffUpdatedListener is null) throw new ArgumentNullException(nameof(onDebuffUpdatedListener));
        onDebuffsUpdated?.RemoveListener(onDebuffUpdatedListener);
    }

    /// <summary>
    /// Disabling (or destroying) the object stops its coroutines, so running debuffs would never reach their
    /// end and their icons would stay up. End them properly instead: undo each, and report 0 stacks.
    /// </summary>
    void OnDisable()
    {
        if (stackCounts == null || stackCounts.Count == 0) return;
        try { ClearDebuffs(); }
        catch (MissingReferenceException) { }   // scene teardown: what an Undo would touch may already be gone
    }

    /// <summary>Stacks currently running for this debuff.</summary>
    public int GetStackCount(Debuff debuff) => debuff && stackCounts.TryGetValue(debuff, out int count) ? count : 0;

    public bool HasDebuff(Debuff debuff) => GetStackCount(debuff) > 0;

    /// <summary>Strength and seconds left of every running stack of a debuff (Frostbite converts them).</summary>
    public List<(float strength, float remaining)> GetStacks(Debuff debuff)
    {
        List<(float, float)> stacks = new ();
        if (debuff && running.TryGetValue(debuff, out List<RunningDebuff> list))
            foreach (RunningDebuff r in list) stacks.Add((r.strength, Mathf.Max(r.endTime - Time.time, 0)));
        return stacks;
    }

    /// <summary>Every debuff with at least one stack running (Frostbite reads these, Bubble checks Burned).</summary>
    public IEnumerable<Debuff> ActiveDebuffs => stackCounts.Keys;

    /// <summary>
    /// Ends every stack of a debuff early, undoing what each stack changed (see Debuff.Apply / Undo).
    /// </summary>
    public void RemoveDebuff(Debuff debuff)
    {
        if (!debuff || !running.TryGetValue(debuff, out List<RunningDebuff> list)) return;
        foreach (RunningDebuff r in list.ToArray())
        {
            if (r.routine != null) StopCoroutine(r.routine);
            debuff.Undo(r.state, this);
        }
        list.Clear();
        running.Remove(debuff);
        stackCounts.Remove(debuff);
        onDebuffsUpdated?.Invoke(debuff, 0);
    }

    /// <summary>Removes every debuff (Cleanse-style effects).</summary>
    public void ClearDebuffs()
    {
        foreach (Debuff debuff in new List<Debuff>(stackCounts.Keys)) RemoveDebuff(debuff);
    }

    /// <summary>
    /// Adds one stack. <paramref name="potency"/> is the inflictor's disruption potency (Player.PotencyOf):
    /// above 1 it strengthens elemental statuses, each in its own way (Debuff.Disrupt).
    /// </summary>
    public void InflictDebuff(Debuff debuff, float duration, float strength, float potency = 1)
    {
        if (!debuff) return;
        if (potency <= 0) throw new ArgumentOutOfRangeException(nameof(potency));
        if (!Mathf.Approximately(potency, 1)) debuff.Disrupt(ref duration, ref strength, potency);
        if (stackCounts.ContainsKey(debuff))
        {
            if (stackCounts[debuff] >= debuff.MaxStackCount) return;
            stackCounts[debuff]++;
        }
        else
        {
            stackCounts.Add(debuff, 1);
        }
        RunningDebuff entry = new () { strength = strength, endTime = Time.time + duration, potency = potency };
        if (!running.TryGetValue(debuff, out List<RunningDebuff> list)) running[debuff] = list = new ();
        list.Add(entry);
        entry.routine = StartCoroutine(DebuffCoroutine(debuff, duration, strength, entry));
    }
}

[Serializable]
public struct DebuffData
{
    [SerializeField] float duration, strength;
    [SerializeField] Debuff debuff;

    public DebuffData(float duration, float strength, Debuff debuff)
    {
        this.duration = duration;
        this.strength = strength;
        this.debuff = debuff;
    }

    public float Duration => duration;
    public float Strength => strength;
    public Debuff Debuff => debuff;
}

/// <summary>States a control debuff switches on.</summary>
public enum ControlEffect
{
    Stunned,        // can't move, attack or use skills
    Immobilized,    // can't move
    Disarmed,       // can't attack
    Blinded,        // enemies: detection range cut, lose targets further away
    Invisible,      // enemies stop targeting this
    Infected        // enemy fights for the player
}

/// <summary>Damage values a debuff can shift. Amounts add up: 0.3 + 0.2 = 0.5.</summary>
public enum DamageModifier
{
    DamageDealtDown,      // DamageDown: deals less damage
    DamageTakenUp,        // Vulnerable: takes more damage from everything
    MagicDefenseDown,     // takes more damage from Magic hits (Fracture)
    PhysicalDefenseDown   // takes more damage from Physical hits
}
