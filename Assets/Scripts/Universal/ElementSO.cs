using UnityEngine;

/// <summary>
/// A damage element (Fire, Water, ...). One asset per element in ScriptableObjects/Enums/Element, all listed in
/// the ElementRegistry. Holds what used to be switch statements over the enum: damage-number colour, skill-bar
/// icon, tome scroll sprite and the stat that boosts it. Its UI name is the asset's name. A null element is an untyped hit (white numbers, no bonus).
/// To add an element: create the asset, fill these fields and add it to the registry.
/// </summary>
[CreateAssetMenu(menuName = "Enums/Element")]
public class ElementSO : EnumSO
{
    [Tooltip("Colour of damage numbers for hits of this element.")]
    [SerializeField] Color damageColor = Color.white;
    [Tooltip("Icon on the skill bar for tomes of this element. Empty = none.")]
    [SerializeField] Sprite icon;
    [Tooltip("Item sprite given to skill tomes of this element when the element is picked (Chained uses the Physical scroll).")]
    [SerializeField] Sprite scrollSprite;
    [Tooltip("The player's stat that boosts outgoing hits of this element. Empty = no bonus stat.")]
    [SerializeField] StatSO damageBonusStat;

    public Color DamageColor => damageColor;
    public Sprite Icon => icon;
    public Sprite ScrollSprite => scrollSprite;
    public StatSO DamageBonusStat => damageBonusStat;
}
