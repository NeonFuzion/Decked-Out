using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class ItemSlot : Slot, IDropHandler
{
    [Tooltip("Raised when an item is dropped on this slot (ScriptableObjects/Events/DropItem).")]
    [SerializeField] SlotEventChannelSO dropItem;
    [SerializeField] UnityEvent<int, SlotType> onSetData;

    public override void Initialize(Inventory inventory, int index, SlotType slotType)
    {
        base.Initialize(inventory, index, slotType);
        onSetData?.Invoke(index, slotType);
    }

    public void OnDrop(PointerEventData eventData)
    {
        dropItem.Raise(new SlotAddress(index, slotType));
    }
}
