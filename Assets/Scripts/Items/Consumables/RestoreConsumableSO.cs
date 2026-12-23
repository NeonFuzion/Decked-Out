using UnityEngine;

/// <summary>A consumable that restores health and/or mana at once (Gel Draught, Bloom Nectar).</summary>
[CreateAssetMenu(menuName = "Item/Consumable/Restore")]
public class RestoreConsumableSO : ConsumablesSO
{
    [SerializeField] int healAmount;
    [SerializeField] float manaAmount;

    public override void ActivateEffect(HotbarManager hotbarManager)
    {
        if (hotbarManager is null) throw new System.ArgumentNullException(nameof(hotbarManager));
        if (healAmount > 0 && hotbarManager.TryGetComponent(out Health health)) health.Heal(healAmount);
        if (manaAmount > 0 && hotbarManager.TryGetComponent(out Player player)) player.ReplenishMana(manaAmount);
    }
}
