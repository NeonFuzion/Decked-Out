using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The player's active buffs, for the HUD (BuffBar shows them under the health and mana bars).
/// One entry per source (a skill tome, a consumable): a source can hold a buff open until it lets go
/// (<see cref="Show"/> with no duration, then <see cref="Hide"/>), keep it for a set time, or both.
/// This only tracks what to show; the stat changes themselves live on Player (AddBuff / AddTemporaryBuff).
/// Player adds this component at runtime if the prefab doesn't have it.
/// </summary>
public class PlayerBuffs : MonoBehaviour
{
    public class Entry
    {
        public object Source { get; internal set; }
        public Sprite Icon { get; internal set; }
        /// <summary>How many open-ended holds keep it up (Show with no duration).</summary>
        public int Holds { get; internal set; }
        /// <summary>When the timed part runs out (0 = not timed).</summary>
        public float EndTime { get; internal set; }
        /// <summary>Length of the current timed part, for the countdown ring.</summary>
        public float Duration { get; internal set; }
        public bool IsTimed => EndTime > Time.time;
        public float Remaining => Mathf.Max(EndTime - Time.time, 0);
        /// <summary>Timed and nothing else holding it: the HUD shows a countdown.</summary>
        public bool ShowsCountdown => Holds == 0 && IsTimed && Duration > 0;
    }

    readonly List<Entry> entries = new ();

    public IReadOnlyList<Entry> Entries => entries;

    /// <summary>Raised when a buff appears or disappears.</summary>
    public event Action Changed;

    /// <summary>
    /// Shows a buff for a source. duration 0 = until <see cref="Hide"/> (each call needs one Hide); otherwise it
    /// stays at least that many seconds from now.
    /// </summary>
    public Entry Show(object source, Sprite icon, float duration = 0)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        Entry entry = Find(source);
        bool added = entry == null;
        if (added)
        {
            entry = new Entry { Source = source };
            entries.Add(entry);
        }
        if (icon) entry.Icon = icon;
        if (duration > 0)
        {
            float end = Time.time + duration;
            if (end > entry.EndTime)
            {
                entry.EndTime = end;
                entry.Duration = duration;
            }
        }
        else entry.Holds++;

        if (added) Changed?.Invoke();
        return entry;
    }

    /// <summary>Lets go of one open-ended hold. The buff disappears once nothing holds it and its time is up.</summary>
    public void Hide(object source)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        Entry entry = Find(source);
        if (entry == null) return;
        entry.Holds = Mathf.Max(entry.Holds - 1, 0);
        if (entry.Holds == 0 && !entry.IsTimed) Remove(entry);
    }

    /// <summary>Removes a source's buff entirely, holds and time.</summary>
    public void Clear(object source)
    {
        if (source is null) throw new ArgumentNullException(nameof(source));
        Entry entry = Find(source);
        if (entry != null) Remove(entry);
    }

    public bool Has(object source) => source != null && Find(source) != null;

    Entry Find(object source)
    {
        foreach (Entry e in entries)
            if (Equals(e.Source, source)) return e;
        return null;
    }

    void Remove(Entry entry)
    {
        if (entries.Remove(entry)) Changed?.Invoke();
    }

    void Update()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
        {
            Entry e = entries[i];
            if (e.Holds == 0 && !e.IsTimed) Remove(e);
        }
    }
}
