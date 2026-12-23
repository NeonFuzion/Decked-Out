using UnityEngine;

/// <summary>Carries an inventory slot: Pickup Item (drag starts) and Drop Item (drag ends on a slot).</summary>
[CreateAssetMenu(menuName = "Events/Slot Event Channel")]
public class SlotEventChannelSO : EventChannelSO<SlotAddress> { }

/// <summary>Which inventory slot: its index within its kind of slot.</summary>
public struct SlotAddress
{
    public int Index;
    public SlotType Type;

    public SlotAddress(int index, SlotType type)
    {
        Index = index;
        Type = type;
    }
}
