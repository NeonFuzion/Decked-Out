using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using UnityEngine.Events;

public class DragAndDrop : MonoBehaviour, IEndDragHandler, IDragHandler, IBeginDragHandler
{
    [Tooltip("Raised when a drag starts (ScriptableObjects/Events/PickupItem).")]
    [SerializeField] SlotEventChannelSO pickupItem;
    [Tooltip("A drop anywhere ends this drag (ScriptableObjects/Events/DropItem).")]
    [SerializeField] SlotEventChannelSO dropItem;
    [SerializeField] UnityEvent onStartDrag, onEndDrag;

    int index;
    SlotType slotType;

    Image image;
    Transform postDragParent;

    public void OnBeginDrag(PointerEventData eventData)
    {
        image.raycastTarget = false;
        postDragParent = transform.parent;
        transform.SetParent(transform.root);
        onStartDrag?.Invoke();
        pickupItem.Raise(new SlotAddress(index, slotType));
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = MainCamera.MouseWorldPosition();
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        image.raycastTarget = true;
        transform.SetParent(postDragParent);
        onEndDrag?.Invoke();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        image = GetComponent<Image>();

        dropItem.Subscribe(EndDragOnDrop);
    }

    void OnDestroy()
    {
        if (dropItem) dropItem.Unsubscribe(EndDragOnDrop);
    }

    /// <summary>Drop Item listener: an item was dropped on some slot, so this drag (if it's the one) is over.</summary>
    void EndDragOnDrop(SlotAddress slot)
    {
        if (!image || image.raycastTarget) return;
        OnEndDrag(null);
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Initialize(int index, SlotType slotType)
    {
        this.index = index;
        this.slotType = slotType;
    }
}
