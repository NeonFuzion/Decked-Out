using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool of enemy status bars in the scene's UI canvas. Enemies reach it through the StatusBarChannel asset: the
/// pool registers itself on the channel in OnEnable and unregisters in OnDisable. Bars it creates get their debuff
/// icons from <see cref="iconPool"/>.
/// </summary>
public class StatusBarObjectPool : MonoBehaviour
{
    [SerializeField] GameObject prefabStatusBar, prefabBossStatusBar, prefabHealthBar;
    [SerializeField] Transform canvas;
    [Tooltip("The channel enemies ask for bars on (ScriptableObjects/Events/StatusBarChannel).")]
    [SerializeField] StatusBarChannelSO channel;
    [Tooltip("The scene's debuff icon pool, handed to every bar this pool creates.")]
    [SerializeField] DebuffIconObjectPool iconPool;

    readonly List<StatusBar> statusBars = new ();

    void Awake()
    {
        if (!channel) throw new System.InvalidOperationException($"{name}: Channel is not assigned (run Tools/Decked-Out/Migrate Enums To Assets).");
        if (!iconPool) throw new System.InvalidOperationException($"{name}: Icon Pool is not assigned (run Tools/Decked-Out/Migrate Enums To Assets).");
    }

    void OnEnable()
    {
        if (channel) channel.Register(this);
    }

    void OnDisable()
    {
        if (channel) channel.Unregister(this);
    }

    /// <summary>A free bar (or a new one) set up for the request. Called through StatusBarChannelSO.Retrieve.</summary>
    public StatusBar RetrieveEnemyStatusBar(StatusBarRequest request)
    {
        StatusBar statusBar = statusBars.Find(bar => !bar.gameObject.activeInHierarchy);

        if (!statusBar)
        {
            statusBar = Instantiate(prefabStatusBar, canvas).GetComponent<StatusBar>();
            statusBar.SetIconPool(iconPool);
            statusBars.Add(statusBar);
        }

        statusBar.Initialize(request);
        statusBar.gameObject.SetActive(true);
        return statusBar;
    }

    /// <summary>Clears a bar and puts it back in the pool. Called through StatusBarChannelSO.Return.</summary>
    public void ReturnEnemyStatusBar(StatusBar statusBar)
    {
        if (statusBar is null) throw new System.ArgumentNullException(nameof(statusBar));
        statusBar.Uninitialize();
        statusBar.gameObject.SetActive(false);
    }
}
