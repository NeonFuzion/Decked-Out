using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Every element, in display order. The order matches the old Element enum, which EnumMigration relies on.
/// Passed in by [SerializeField] where code needs the full list; never looked up at runtime.
/// </summary>
[CreateAssetMenu(menuName = "Enums/Element Registry")]
public class ElementRegistrySO : ScriptableObject
{
    [Tooltip("Every element, in display order. New elements go at the end.")]
    [SerializeField] ElementSO[] elements;

    public IReadOnlyList<ElementSO> All => elements;
}
