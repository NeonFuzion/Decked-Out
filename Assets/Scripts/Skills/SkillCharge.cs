using UnityEngine;

/// <summary>
/// The charge-up look of a skill (made by Tools > Decked-Out > Create Skill Effects as Charge&lt;Element&gt;).
/// SkillManager plays it over the wind-up of every cast animation and bursts it on the clip's first event.
/// Particles are drawn in from a ring around the caster; as <see cref="Level"/> rises from 0 to 1 they come faster,
/// denser and swirl harder, and the glow in the middle grows. At full charge the whole effect pulses.
/// <see cref="Finish"/> fires the release layers (a ring and a burst of sparks, bigger the fuller the charge)
/// and lets the effect fade out.
/// Started by SkillTomeSO.StartCharge: either filled over a set time, or set each tick with SkillTomeSO.SetCharge.
/// </summary>
[RequireComponent(typeof(SkillObject))]
public class SkillCharge : MonoBehaviour
{
    [Tooltip("Looping layers: their emission and swirl scale with the charge.")]
    [SerializeField] ParticleSystem[] chargeLayers = new ParticleSystem[0];
    [Tooltip("Layers that grow with the charge (the glow in the middle).")]
    [SerializeField] Transform[] growLayers = new Transform[0];
    [Tooltip("One-shot layers fired by Finish, each emitting its count (scaled by the charge).")]
    [SerializeField] ParticleSystem[] releaseLayers = new ParticleSystem[0];
    [SerializeField] int[] releaseCounts = new int[0];
    [Tooltip("Scaled for the pulse at full charge.")]
    [SerializeField] Transform pulseRoot;

    const float MinRate = 0.3f, MaxRate = 1.8f, MinSwirl = 0.6f, MaxSwirl = 2.2f, MinGrow = 0.55f, MaxGrow = 1.4f;
    const float PulseSize = 0.08f, PulseSpeed = 14f;
    const float InitialBurst = 0.12f;   // seconds' worth of each layer's full rate emitted at once on Begin

    SkillObject skillObject;
    float[] baseRate, baseSwirl;
    float level, fillTime;
    bool manual, finished;

    /// <summary>How full the charge is, 0 to 1.</summary>
    public float Level => level;
    public bool IsFull => level >= 1;

    /// <summary>Editor: wires the layers (Create Skill Effects).</summary>
    public void Setup(ParticleSystem[] charge, Transform[] grow, ParticleSystem[] release, int[] counts, Transform pulse)
    {
        chargeLayers = charge;
        growLayers = grow;
        releaseLayers = release;
        releaseCounts = counts;
        pulseRoot = pulse;
    }

    void Awake()
    {
        skillObject = GetComponent<SkillObject>();
        baseRate = new float[chargeLayers.Length];
        baseSwirl = new float[chargeLayers.Length];
        for (int i = 0; i < chargeLayers.Length; i++)
        {
            if (!chargeLayers[i]) continue;
            baseRate[i] = chargeLayers[i].emission.rateOverTimeMultiplier;
            baseSwirl[i] = chargeLayers[i].velocityOverLifetime.enabled ? chargeLayers[i].velocityOverLifetime.orbitalZMultiplier : 0;
        }
    }

    void OnEnable()
    {
        level = 0;
        fillTime = 0;
        manual = false;
        finished = false;
        if (pulseRoot) pulseRoot.localScale = Vector3.one;
        foreach (ParticleSystem layer in releaseLayers)
            if (layer) layer.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        Apply();
    }

    /// <summary>Starts from empty. fillSeconds &gt; 0 fills it over that time; 0 leaves it to <see cref="SetLevel"/>.</summary>
    public void Begin(float fillSeconds)
    {
        fillTime = Mathf.Max(0, fillSeconds);
        manual = fillTime <= 0;
        level = 0;
        Apply();
        // Wind-ups are short: start with a ring of particles already gathering so it reads at once.
        for (int i = 0; i < chargeLayers.Length; i++)
            if (chargeLayers[i] && baseRate[i] > 0) chargeLayers[i].Emit(Mathf.CeilToInt(baseRate[i] * InitialBurst));
    }

    /// <summary>Sets the charge directly (the skill measures it itself, like Resonance's damage multiplier).</summary>
    public void SetLevel(float value)
    {
        manual = true;
        level = Mathf.Clamp01(value);
        Apply();
    }

    /// <summary>Ends the charge: fires the release burst if asked, then fades out and goes back to the pool.</summary>
    public void Finish(bool burst)
    {
        if (finished) return;
        finished = true;
        if (pulseRoot) pulseRoot.localScale = Vector3.one;
        if (burst)
        {
            float scale = Mathf.Lerp(0.5f, 1f, level);
            for (int i = 0; i < releaseLayers.Length; i++)
            {
                if (!releaseLayers[i]) continue;
                int count = i < releaseCounts.Length ? releaseCounts[i] : 1;
                releaseLayers[i].Play(false);
                releaseLayers[i].Emit(Mathf.Max(1, Mathf.RoundToInt(count * scale)));
            }
        }
        skillObject.Release();
    }

    void LateUpdate()
    {
        if (finished || skillObject.IsReleased) return;
        if (!manual && fillTime > 0) level = Mathf.Clamp01(skillObject.Age / fillTime);
        Apply();
        if (pulseRoot) pulseRoot.localScale = Vector3.one * (IsFull ? 1 + PulseSize * Mathf.Sin(Time.time * PulseSpeed) : 1);
    }

    void Apply()
    {
        if (baseRate == null) return;
        float eased = level * level * (3 - 2 * level);
        for (int i = 0; i < chargeLayers.Length; i++)
        {
            ParticleSystem layer = chargeLayers[i];
            if (!layer) continue;
            ParticleSystem.EmissionModule emission = layer.emission;
            emission.rateOverTimeMultiplier = baseRate[i] * Mathf.Lerp(MinRate, MaxRate, eased);
            if (baseSwirl[i] != 0)
            {
                ParticleSystem.VelocityOverLifetimeModule vel = layer.velocityOverLifetime;
                vel.orbitalZMultiplier = baseSwirl[i] * Mathf.Lerp(MinSwirl, MaxSwirl, eased);
            }
        }
        float grow = Mathf.Lerp(MinGrow, MaxGrow, eased);
        foreach (Transform layerTransform in growLayers) if (layerTransform) layerTransform.localScale = Vector3.one * grow;
    }
}
