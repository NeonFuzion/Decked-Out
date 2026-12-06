using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Game-wide events. Every MonoBehaviour that adds a listener removes it in OnDestroy,
/// so destroyed objects are never called after a scene change.
/// </summary>
public static class EventManager
{
    public static UnityEvent OnRoomCleared = new (), OnRoomChanged = new (), OnCombatStarted = new (), OnCombatEnded = new (), OnInventoryUpdated = new (), OnUnfocusItem = new (), OnOpenCraftingMenu = new ();
    public static UnityEvent<int, SlotType> OnPickupItem = new (), OnDropItem = new ();
    public static UnityEvent<ItemStack> OnFocusItem = new ();
    public static UnityEvent<GameObject> OnMenuOpened = new ();
    public static UnityEvent<DialogueData[]> OnDialogueStarted = new ();

    /// <summary>Raised once per kill the player lands, with the hit that killed.</summary>
    public static UnityEvent<AttackData> OnKill = new ();
}