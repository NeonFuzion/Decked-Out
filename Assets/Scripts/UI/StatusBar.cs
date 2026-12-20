using UnityEngine;

public class StatusBar : MonoBehaviour
{
    HealthBar healthBarScript;
    StaggerBar staggerBarScript;
    DebuffBar debuffBarScript;
    Health healthScript;
    Stagger staggerScript;
    DebuffManager debuffManagerScript;

    void Awake()
    {
        healthBarScript = GetComponent<HealthBar>();
        staggerBarScript = GetComponent<StaggerBar>();
        debuffBarScript = GetComponent<DebuffBar>();
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        
    }

    public void Initialize(Health healthScript, Stagger staggerScript, DebuffManager debuffManagerScript,
        Transform target, StatusBarMode statusBarMode)
    {
        if (healthScript is null) throw new System.ArgumentNullException(nameof(healthScript));
        if (staggerScript is null) throw new System.ArgumentNullException(nameof(staggerScript));
        if (target is null) throw new System.ArgumentNullException(nameof(target));
        this.healthScript = healthScript;
        this.staggerScript = staggerScript;
        this.debuffManagerScript = debuffManagerScript;

        staggerBarScript?.Initialize();
        staggerScript.Initialize((float percentage) => staggerBarScript.SetFill(percentage),
            (float duration) => staggerBarScript.SetRefilling(duration));

        debuffManagerScript?.Initialize((Debuff debuff, int stackCount) => debuffBarScript.IncrementDebuff(debuff, stackCount));

        healthScript.OnHealthChanged.AddListener((float percentage) => healthBarScript.SetFill(percentage));
        healthBarScript.Initialize(statusBarMode switch
        {
            StatusBarMode.Moving => target,
            StatusBarMode.Boss => UIManager.Instance.BossBarParent,
            _ => null
        });

        transform.position = target.position;
    }

    public void Uninitialize()
    {
        healthScript.OnHealthChanged?.RemoveListener(healthBarScript.SetFill);
        staggerScript?.Uninitialize();
        debuffManagerScript?.Uninitialize();
    }
}

public enum StatusBarMode { None, Moving, Static, Boss }