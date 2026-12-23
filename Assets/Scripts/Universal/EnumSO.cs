using UnityEngine;

/// <summary>
/// Base for asset-based enums: one asset per value, compared by reference (==). Used instead of a C# enum for
/// lists that grow with content (stats, elements), so adding a value never renumbers what assets have saved.
/// </summary>
public abstract class EnumSO : ScriptableObject
{
    /// <summary>Name shown in the UI: the asset's name, unless a subclass gives it its own (StatSO).</summary>
    public virtual string DisplayName => name;
    public override string ToString() => DisplayName;
}
