using UnityEngine;

/// <summary>
/// A character stat (Attack, Mana, Move Speed, ...). One asset per stat in ScriptableObjects/Enums/Stat, all listed
/// in the StatRegistry. To add a stat: create the asset, add it to the registry's list, and give it a named slot
/// on StatRegistrySO only if code needs that particular stat.
/// </summary>
[CreateAssetMenu(menuName = "Enums/Stat")]
public class StatSO : EnumSO
{
    [Tooltip("Name shown in the UI (\"Move Speed\"). Empty = the asset's name.")]
    [SerializeField] string displayName;
    [Tooltip("Stored as a fraction (0.2 = +20%) and shown with a % sign.")]
    [SerializeField] bool isPercentage;
    [Tooltip("Value every character starts with unless its prefab lists the stat (Character.BuildStats).")]
    [SerializeField] float defaultValue;

    public override string DisplayName => string.IsNullOrEmpty(displayName) ? name : displayName;
    public bool IsPercentage => isPercentage;
    public float DefaultValue => defaultValue;

    /// <summary>An amount of this stat as UI text: "20%" for percentage stats (0.2), "5" for flat ones.</summary>
    public string FormatAmount(float amount) => isPercentage ? amount * 100 + "%" : amount.ToString();
}
