using UnityEngine;

/// <summary>
/// An event channel with one payload. Subclass it per payload type so Unity can create the asset
/// (ItemStackEventChannelSO, SlotEventChannelSO, ...). Same rules as VoidEventChannelSO.
/// </summary>
public abstract class EventChannelSO<T> : ScriptableObject
{
    event System.Action<T> raised;

    public void Raise(T value) => raised?.Invoke(value);

    public void Subscribe(System.Action<T> listener)
    {
        if (listener is null) throw new System.ArgumentNullException(nameof(listener));
        raised += listener;
    }

    public void Unsubscribe(System.Action<T> listener) => raised -= listener;

    void OnDisable() => raised = null;
}
