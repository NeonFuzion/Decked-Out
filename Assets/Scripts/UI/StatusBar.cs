using UnityEngine;

/// <summary>
/// An enemy's floating bar: health, stagger and debuff icons, following the enemy. Pooled by StatusBarObjectPool,
/// which sets it up with Initialize and clears it with Uninitialize when the enemy dies.
/// </summary>
public class StatusBar : MonoBehaviour
{
    HealthBar healthBarScript;
    StaggerBar staggerBarScript;
    DebuffBar debuffBarScript;
    Health healthScript;
    Stagger staggerScript;
    DebuffManager debuffManagerScript;
    UnityEngine.Events.UnityAction<Debuff, int> debuffListener;

    void Awake()
    {
        healthBarScript = GetComponent<HealthBar>();
        staggerBarScript = GetComponent<StaggerBar>();
        debuffBarScript = GetComponent<DebuffBar>();
    }

    /// <summary>The pool the debuff icons come from. Set once by StatusBarObjectPool when it creates the bar.</summary>
    public void SetIconPool(DebuffIconObjectPool iconPool)
    {
        if (!iconPool) throw new System.ArgumentNullException(nameof(iconPool));
        if (!debuffBarScript) debuffBarScript = GetComponent<DebuffBar>();
        if (debuffBarScript) debuffBarScript.SetIconPool(iconPool);
    }

    /// <summary>Attaches the bar to a target: listens to its health, stagger and debuffs from now on.</summary>
    public void Initialize(StatusBarRequest request)
    {
        if (!request.Health) throw new System.ArgumentException("Health is required.", nameof(request));
        if (!request.Stagger) throw new System.ArgumentException("Stagger is required.", nameof(request));
        if (!request.Target) throw new System.ArgumentException("Target is required.", nameof(request));
        healthScript = request.Health;
        staggerScript = request.Stagger;
        debuffManagerScript = request.Debuffs;
        Transform target = request.Target;

        staggerBarScript?.Initialize();
        staggerScript.Initialize((float percentage) => staggerBarScript.SetFill(percentage),
            (float duration) => staggerBarScript.SetRefilling(duration));

        // Start from a clean icon row (this bar may have been used by another enemy), then show what the target has.
        if (debuffBarScript)
        {
            debuffBarScript.Sync(debuffManagerScript);
            if (debuffManagerScript)
            {
                debuffListener = debuffBarScript.IncrementDebuff;
                debuffManagerScript.Initialize(debuffListener);
            }
        }

        healthScript.OnHealthChanged.AddListener(healthBarScript.SetFill);   // same delegate, so Uninitialize can remove it
        healthBarScript.Initialize(request.Mode == StatusBarMode.Moving ? target : null);

        transform.position = target.position;
    }

    public void Uninitialize()
    {
        if (healthScript) healthScript.OnHealthChanged?.RemoveListener(healthBarScript.SetFill);
        if (staggerScript) staggerScript.Uninitialize();
        if (debuffManagerScript && debuffListener != null) debuffManagerScript.Uninitialize(debuffListener);
        debuffListener = null;
        if (debuffBarScript) debuffBarScript.Clear();   // icons go back to their pool, not along with this bar
        healthScript = null;
        staggerScript = null;
        debuffManagerScript = null;
    }
}

/// <summary>Moving: the bar follows its target. Static: it stays where it was placed. (Bosses use BossHealthBar.)</summary>
public enum StatusBarMode { None, Moving, Static }