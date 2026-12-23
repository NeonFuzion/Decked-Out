using UnityEngine;

/// <summary>
/// Event channel between enemies and the scene's StatusBarObjectPool. Enemies are prefabs spawned at runtime, so
/// they can't hold a reference to the pool: they hold this asset instead (ScriptableObjects/Events/StatusBarChannel)
/// and ask it for a bar in Start and hand it back on death. The pool registers itself as the provider in OnEnable
/// and unregisters in OnDisable. With no pool in the scene, Retrieve returns null and the enemy has no bar.
/// </summary>
[CreateAssetMenu(menuName = "Events/Status Bar Channel")]
public class StatusBarChannelSO : ScriptableObject
{
    StatusBarObjectPool provider;

    /// <summary>Called by the pool in OnEnable. A second pool replaces the first.</summary>
    public void Register(StatusBarObjectPool pool)
    {
        if (pool is null) throw new System.ArgumentNullException(nameof(pool));
        provider = pool;
    }

    /// <summary>Called by the pool in OnDisable. Ignored if another pool has taken over since.</summary>
    public void Unregister(StatusBarObjectPool pool)
    {
        if (provider == pool) provider = null;
    }

    /// <summary>A bar set up for the request, or null when no pool is listening.</summary>
    public StatusBar Retrieve(StatusBarRequest request) => provider ? provider.RetrieveEnemyStatusBar(request) : null;

    /// <summary>Returns a bar from Retrieve. Without a pool listening, the bar is just disabled.</summary>
    public void Return(StatusBar statusBar)
    {
        if (statusBar is null) throw new System.ArgumentNullException(nameof(statusBar));
        if (provider) provider.ReturnEnemyStatusBar(statusBar);
        else statusBar.gameObject.SetActive(false);
    }
}

/// <summary>What a status bar should follow and show. Target, Health and Stagger are required; Debuffs is optional.</summary>
public struct StatusBarRequest
{
    /// <summary>Transform the bar sits on (StatusBarMode.Moving).</summary>
    public Transform Target;
    public Health Health;
    public Stagger Stagger;
    /// <summary>Null = no debuff icons.</summary>
    public DebuffManager Debuffs;
    public StatusBarMode Mode;
}
