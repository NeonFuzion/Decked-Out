using System.Collections.Generic;
using UnityEngine;

public class StatusBarObjectPool : MonoBehaviour
{
    public static StatusBarObjectPool Instance;

    [SerializeField] GameObject prefabStatusBar, prefabBossStatusBar, prefabHealthBar;
    [SerializeField] Transform canvas;

    List<StatusBar> statusBars;
    List<HealthBar> healthBars;

    void Awake()
    {
        if (Instance) return;
        Instance = this;
        statusBars = new ();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public StatusBar RetrieveEnemyStatusBar(Transform target, Health healthScript, Stagger stagger, DebuffManager debuffManager, StatusBarMode statusBarMode)
    {
        StatusBar statusBar = statusBars.Find(bar => !bar.gameObject.activeInHierarchy);
        
        if (!statusBar)
        {
            statusBar = Instantiate(prefabStatusBar, canvas).GetComponent<StatusBar>();
            statusBars.Add(statusBar);
        }

        statusBar.Initialize(healthScript, stagger, debuffManager, target, statusBarMode);
        statusBar.gameObject.SetActive(true);
        return statusBar;
    }

    public void ReturnEnemyStatusBar(StatusBar statusBar)
    {
        if (statusBar is null) throw new System.ArgumentNullException(nameof(statusBar));
        statusBar.Uninitialize();
        statusBar.gameObject.SetActive(false);
    }
}