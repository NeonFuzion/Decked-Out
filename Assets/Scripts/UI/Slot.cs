using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public abstract class Slot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("Hovering the slot shows its item (ScriptableObjects/Events/FocusItem).")]
    [SerializeField] protected ItemStackEventChannelSO focusItem;
    [Tooltip("Leaving the slot hides the item card (ScriptableObjects/Events/UnfocusItem).")]
    [SerializeField] protected VoidEventChannelSO unfocusItem;
    [SerializeField] protected TextMeshProUGUI amountText;
    [SerializeField] protected Image backgroundImage, image;
    [SerializeField] protected GameObject emptyImage;

    protected Inventory inventory;
    protected int index;
    protected bool isEmpty;
    protected SlotType slotType;

    protected virtual void SetAmount(int amount)
    {
        amountText.SetText(amount <= 1 ? "" : amount.ToString());
    }

    protected virtual void FocusOnItem()
    {
        if (!inventory) return;   // not set up by an InventoryInterface (crafting slots override this)
        ItemStack output = null;
        switch (slotType)
        {
            case SlotType.Equipment: output = ItemStack.ToStack(inventory.GetEquipmentAtIndex(index)); break;
            case SlotType.Item: output = inventory.GetItemAtIndex(index); break;
            case SlotType.Consumable: output = inventory.GetHotbarItemAtIndex(index); break;
        }

        if (output == null) return;
        if (focusItem) focusItem.Raise(output);
    }

    public virtual void UpdateItem(Sprite sprite, int amount)
    {
        isEmpty = false;

        image.sprite = sprite;
        image.SetNativeSize();
        image.gameObject.SetActive(true);
        emptyImage.SetActive(false);

        if (!amountText) return;
        amountText.gameObject.SetActive(true);
        SetAmount(amount);
    }

    public virtual void ResetItem()
    {
        isEmpty = true;
        image.gameObject.SetActive(false);
        emptyImage.SetActive(true);
        
        if (!amountText) return;
        amountText.gameObject.SetActive(false);
    }

    /// <summary>Which inventory entry this slot shows: hovering it focuses that item.</summary>
    public virtual void Initialize(Inventory inventory, int index, SlotType slotType)
    {
        if (!inventory) throw new System.ArgumentNullException(nameof(inventory));
        this.inventory = inventory;
        this.index = index;
        this.slotType = slotType;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isEmpty) return;
        FocusOnItem();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (isEmpty) return;
        if (unfocusItem) unfocusItem.Raise();
    }
}

public enum SlotType { None, Item, Equipment, Consumable, Armor, SkillTome }
