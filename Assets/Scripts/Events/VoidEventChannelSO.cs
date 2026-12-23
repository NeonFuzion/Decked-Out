using UnityEngine;

/// <summary>
/// An event channel with no payload (Room Changed, Inventory Updated, Unfocus Item). One asset per event in
/// ScriptableObjects/Events. Raisers hold the asset as a [SerializeField] and call Raise; listeners Subscribe and
/// Unsubscribe in pairs (OnEnable/OnDisable, or Awake/OnDestroy for objects that hide themselves while they wait).
/// </summary>
[CreateAssetMenu(menuName = "Events/Void Event Channel")]
public class VoidEventChannelSO : ScriptableObject
{
    event System.Action raised;

    public void Raise() => raised?.Invoke();

    public void Subscribe(System.Action listener)
    {
        if (listener is null) throw new System.ArgumentNullException(nameof(listener));
        raised += listener;
    }

    public void Unsubscribe(System.Action listener) => raised -= listener;

    // Listeners never outlive a play session, even with domain reload off.
    void OnDisable() => raised = null;
}
