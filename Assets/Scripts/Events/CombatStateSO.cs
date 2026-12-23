using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Whether a fight is on, plus the Started and Ended events (asset: ScriptableObjects/Events/CombatState).
/// DungeonGenerator calls StartCombat when the player enters an unsafe room and EndCombat when it's cleared.
/// Spawners and the boss listen for Started, treasure chests for Ended; the map, sprint and fast-travel read
/// InCombat. InCombat is already set when the listeners run, and resets to false on every scene load.
/// </summary>
[CreateAssetMenu(menuName = "Events/Combat State")]
public class CombatStateSO : ScriptableObject
{
    event System.Action started, ended;

    /// <summary>True from StartCombat until EndCombat (a room's fight, or the boss).</summary>
    public bool InCombat { get; private set; }

    public void StartCombat()
    {
        InCombat = true;
        started?.Invoke();
    }

    public void EndCombat()
    {
        InCombat = false;
        ended?.Invoke();
    }

    public void SubscribeStarted(System.Action listener)
    {
        if (listener is null) throw new System.ArgumentNullException(nameof(listener));
        started += listener;
    }

    public void UnsubscribeStarted(System.Action listener) => started -= listener;

    public void SubscribeEnded(System.Action listener)
    {
        if (listener is null) throw new System.ArgumentNullException(nameof(listener));
        ended += listener;
    }

    public void UnsubscribeEnded(System.Action listener) => ended -= listener;

    void OnEnable()
    {
        InCombat = false;
        SceneManager.sceneLoaded += ResetOnSceneLoad;
    }

    void OnDisable()
    {
        SceneManager.sceneLoaded -= ResetOnSceneLoad;
        started = null;
        ended = null;
    }

    void ResetOnSceneLoad(Scene scene, LoadSceneMode mode) => InCombat = false;
}
