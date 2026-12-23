using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventoryInterface : MonoBehaviour
{
    [Tooltip("Redraws the slots; also raised after a drop (ScriptableObjects/Events/InventoryUpdated).")]
    [SerializeField] VoidEventChannelSO inventoryUpdated;
    [Tooltip("Remembers which slot a drag started from (ScriptableObjects/Events/PickupItem).")]
    [SerializeField] SlotEventChannelSO pickupItem;
    [Tooltip("Moves the dragged item to the slot it was dropped on (ScriptableObjects/Events/DropItem).")]
    [SerializeField] SlotEventChannelSO dropItem;
    [SerializeField] GameObject playerGameObject;
    [SerializeField] Transform equipmentSlots, itemSlots;
    [SerializeField] TextMeshProUGUI statsDisplay;
    [SerializeField] Color32[] inventoryColors;

    Player player;
    Inventory inventory;
    Menu menu;

    SlotType lastHeldItemSlotType;
    int lastHeldItemIndex;

    // Item slots: the scene's slots are the minimum shown; more are cloned from the first as the inventory grows.
    readonly List<ItemSlot> itemSlotList = new();
    ItemSlot slotTemplate;
    int baseItemSlots, columns = 1, shownItemSlots = -1;

    void OnDestroy()
    {
        if (inventoryUpdated) inventoryUpdated.Unsubscribe(UpdateInventory);
        if (pickupItem) pickupItem.Unsubscribe(PickupItem);
        if (dropItem) dropItem.Unsubscribe(DropItemAndRefresh);
    }

    void DropItemAndRefresh(SlotAddress slot)
    {
        DropItem(slot.Index, slot.Type);
        inventoryUpdated.Raise();
    }

    void Start()
    {
        if (!playerGameObject) throw new System.InvalidOperationException($"{name}: Player Game Object is not assigned.");
        inventory = playerGameObject.GetComponent<Inventory>();
        player = playerGameObject.GetComponent<Player>();
        menu = GetComponent<Menu>();

        SetupItemSlots();
        inventoryUpdated.Subscribe(UpdateInventory);
        pickupItem.Subscribe(PickupItem);
        dropItem.Subscribe(DropItemAndRefresh);

        Initialize();
    }

    void Update()
    {

    }

    void Initialize()
    {
        for (int i = 0; i < 4; i++)
        {
            ItemSlot slot = equipmentSlots.GetChild(i).GetComponent<ItemSlot>();
            slot.Initialize(inventory, i, SlotType.Consumable);
        }
        for (int i = 4; i < equipmentSlots.childCount; i++)
        {
            ItemSlot slot = equipmentSlots.GetChild(i).GetComponent<ItemSlot>();
            slot.Initialize(inventory, i - 4, SlotType.Equipment);
        }
        SetupItemSlots();

        UpdateStatScreen();
    }

    /// <summary>Wraps the item grid in a scroll view and records the scene's slots. Runs once.</summary>
    void SetupItemSlots()
    {
        if (slotTemplate) return;
        if (!itemSlots) throw new System.InvalidOperationException($"{name}: Item Slots is not assigned.");

        itemSlots = ScrollMenu.MakeGridScrollable((RectTransform)itemSlots);
        GridLayoutGroup grid = itemSlots.GetComponent<GridLayoutGroup>();
        columns = grid ? Mathf.Max(1, grid.constraintCount) : 1;

        for (int i = 0; i < itemSlots.childCount; i++)
        {
            ItemSlot slot = itemSlots.GetChild(i).GetComponent<ItemSlot>();
            if (!slot) continue;
            slot.Initialize(inventory, itemSlotList.Count, SlotType.Item);
            itemSlotList.Add(slot);
        }
        if (itemSlotList.Count == 0) throw new System.InvalidOperationException($"{name}: Item Slots has no ItemSlot children.");

        slotTemplate = itemSlotList[0];
        baseItemSlots = itemSlotList.Count;
    }

    /// <summary>
    /// Shows enough item slots for everything in the inventory plus at least one empty slot, in whole rows,
    /// and never fewer than the scene's slots. Extra slots are created as needed and hidden when not.
    /// </summary>
    void ResizeItemSlots()
    {
        int used = inventory.GetItemCount();
        int needed = Mathf.Max(baseItemSlots, Mathf.CeilToInt((used + 1) / (float)columns) * columns);

        while (itemSlotList.Count < needed)
        {
            ItemSlot slot = Instantiate(slotTemplate, itemSlots);
            slot.name = $"ItemSlot ({itemSlotList.Count})";
            slot.Initialize(inventory, itemSlotList.Count, SlotType.Item);
            itemSlotList.Add(slot);
        }
        for (int i = 0; i < itemSlotList.Count; i++)
        {
            bool shown = i < needed;
            if (itemSlotList[i].gameObject.activeSelf != shown) itemSlotList[i].gameObject.SetActive(shown);
        }

        if (needed == shownItemSlots) return;
        shownItemSlots = needed;
        ScrollMenu.Refresh(itemSlots);
    }

    void UpdateStatScreen()
    {
        statsDisplay.SetText(player.GetStats());
    }

    public void UpdateInventory()
    {
        if (!menu.IsOpen) return;
        for (int i = 0; i < 4; i++)
        {
            ItemStack item = inventory.GetHotbarItemAtIndex(i);
            ItemSlot slot = equipmentSlots.GetChild(i).GetComponent<ItemSlot>();

            if (item == null || item.Item == null) slot.ResetItem();
            else slot.UpdateItem(item.Item.ItemSO.Sprite, item.Amount);
        }
        for (int i = 4; i < equipmentSlots.childCount; i++)
        {
            Equipment item = inventory.GetEquipmentAtIndex(i - 4);
            ItemSlot slot = equipmentSlots.GetChild(i).GetComponent<ItemSlot>();

            if (item == null) slot.ResetItem();
            else slot.UpdateItem(item.EquipmentSO.Sprite, 1);
        }
        SetupItemSlots();
        ResizeItemSlots();
        for (int i = 0; i < shownItemSlots; i++)
        {
            ItemStack stack = inventory.GetItemAtIndex(i);
            ItemSlot slot = itemSlotList[i];

            if (stack == null || stack.Amount <= 0 || !stack.Item.ItemSO) slot.ResetItem();
            else slot.UpdateItem(stack.Item.ItemSO.Sprite, stack.Amount);
        }

        UpdateStatScreen();
    }

    void PickupItem(SlotAddress slot)
    {
        lastHeldItemIndex = slot.Index;
        lastHeldItemSlotType = slot.Type;
    }

    void DropItem(int index, SlotType slotType)
    {
        if (index == lastHeldItemIndex && slotType == lastHeldItemSlotType) return;
        ItemStack oldItem = lastHeldItemSlotType switch
        {
            SlotType.Equipment => ItemStack.ToStack(inventory.GetEquipmentAtIndex(lastHeldItemIndex)),
            SlotType.Item => inventory.GetItemAtIndex(lastHeldItemIndex),
            SlotType.Consumable => inventory.GetHotbarItemAtIndex(lastHeldItemIndex),
            _ => null
        };
        ItemStack newItem = slotType switch
        {
            SlotType.Equipment => ItemStack.ToStack(inventory.GetEquipmentAtIndex(index)),
            SlotType.Item => inventory.GetItemAtIndex(index),
            SlotType.Consumable => inventory.GetHotbarItemAtIndex(index),
            _ => null
        };

        SlotType trueOldItemSlotType = SlotType.None, trueNewItemSlotType = SlotType.None;
        switch (oldItem.Item.ItemSO)
        {
            case ConsumablesSO: trueOldItemSlotType = SlotType.Consumable; break;
            case SkillTomeSO: trueOldItemSlotType = SlotType.SkillTome; break;
            case ArmorSO: trueOldItemSlotType = SlotType.Armor; break;
            case ItemSO: trueOldItemSlotType = SlotType.Item; break;
        }
        switch (newItem?.Item.ItemSO)
        {
            case ConsumablesSO: trueNewItemSlotType = SlotType.Consumable; break;
            case SkillTomeSO: trueNewItemSlotType = SlotType.SkillTome; break;
            case ArmorSO: trueNewItemSlotType = SlotType.Armor; break;
            case ItemSO: trueNewItemSlotType = SlotType.Item; break;
        }

        bool areSlotsEqual = slotType == lastHeldItemSlotType;
        if (trueNewItemSlotType != SlotType.None && trueNewItemSlotType != trueOldItemSlotType && !areSlotsEqual) return;
        bool isSuccessful = slotType switch
        {
            SlotType.Equipment => inventory.AddEquipmentAtIndex(oldItem.Item as Equipment, index, out _, areSlotsEqual),
            SlotType.Consumable => inventory.AddHotbarItemAtIndex(oldItem, index, out _),
            SlotType.Item => inventory.AddItemAtIndex(oldItem, index, out _),
            _ => false
        };

        if (!isSuccessful) return;

        // Same item dropped onto its own kind: the add above merged the held stack into the target, so the
        // held slot is now empty. (Swapping here would put the merged stack back in both slots.)
        bool merged = newItem != null && newItem.Item != null
            && newItem.Item.ItemSO == oldItem.Item.ItemSO
            && slotType != SlotType.Equipment
            && !(oldItem.Item.ItemSO is EquipmentSO);

        if (newItem != null && newItem.Item != null && !merged)
        {
            switch (lastHeldItemSlotType)
            {
                case SlotType.Equipment: inventory.AddEquipmentAtIndex(newItem.Item as Equipment, lastHeldItemIndex, out _, areSlotsEqual); break;
                case SlotType.Consumable: inventory.AddHotbarItemAtIndex(newItem, lastHeldItemIndex, out _); break;
                case SlotType.Item: inventory.AddItemAtIndex(newItem, lastHeldItemIndex, out _); break;
            }
        }
        else
        {
            switch (lastHeldItemSlotType)
            {
                case SlotType.Equipment: inventory.RemoveEquipmentAtIndex(lastHeldItemIndex); break;
                case SlotType.Consumable: inventory.RemoveHotbarItemAtIndex(lastHeldItemIndex); break;
                case SlotType.Item: inventory.RemoveItemAtIndex(lastHeldItemIndex); break;
            }
        }
    }
}
