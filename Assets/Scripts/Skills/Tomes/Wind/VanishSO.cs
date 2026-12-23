using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vanish (Wind, Magic, Support): cast it to gain the Vanish buff. Your next dash spends the buff: wind bursts
/// around you, then you vanish briefly (i-frames + Invisible). Damage and cooldown scale with dash strength.
/// Damage Stagger Pairs: [0] burst (damage scales with dash strength). No clip: the cast is instant.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Vanish")]
public class VanishSO : SkillTomeSO
{
    [SerializeField] GameObject burstEffect;
    [SerializeField] float radius = 2.5f, vanishTime = 0.4f;
    [Tooltip("Multiplies the character's dash strength (Character.DashStrength).")]
    [SerializeField] float dashStrengthMultiplier = 1f;
    [Tooltip("Seconds the buff waits for a dash before it fades unused. 0 = until the next dash.")]
    [SerializeField] float buffDuration = 0f;
    [SerializeField] DebuffData invisible;

    // Per player: the buff's expiry time while it's waiting for a dash.
    [NonSerialized] readonly Dictionary<SkillManager, float> primed = new ();
    [NonSerialized] readonly Dictionary<HotbarManager, Action> listeners = new ();

    public override bool IsInstant => true;

    /// <summary>Can't stack: one buff at a time.</summary>
    public override bool CanStart(SkillManager skillManager) => skillManager && !IsPrimed(skillManager);

    bool IsPrimed(SkillManager skillManager)
    {
        if (!primed.TryGetValue(skillManager, out float until)) return false;
        if (Time.time <= until) return true;
        primed.Remove(skillManager);   // faded unused (PlayerBuffs drops the icon on its own)
        return false;
    }

    public override void CastInstant(SkillManager skillManager)
    {
        if (skillManager is null) throw new ArgumentNullException(nameof(skillManager));
        primed[skillManager] = buffDuration > 0 ? Time.time + buffDuration : float.PositiveInfinity;
        ShowBuff(skillManager, buffDuration);
    }

    public override void OnEquipped(HotbarManager hotbar, int slot)
    {
        if (hotbar is null) throw new ArgumentNullException(nameof(hotbar));
        if (!hotbar.Player || listeners.ContainsKey(hotbar)) return;
        Action onDash = () => OnDash(hotbar.GetComponent<SkillManager>());
        listeners[hotbar] = onDash;
        hotbar.Player.Dashed += onDash;
    }

    public override void OnUnequipped(HotbarManager hotbar, int slot)
    {
        if (hotbar is null) throw new ArgumentNullException(nameof(hotbar));
        if (listeners.TryGetValue(hotbar, out Action onDash))
        {
            if (hotbar.Player) hotbar.Player.Dashed -= onDash;
            listeners.Remove(hotbar);
        }
        SkillManager skillManager = hotbar.GetComponent<SkillManager>();
        if (skillManager) Consume(skillManager);
    }

    /// <summary>The dash spends the buff: burst, i-frames, Invisible.</summary>
    void OnDash(SkillManager skillManager)
    {
        if (!skillManager || !IsPrimed(skillManager)) return;
        Consume(skillManager);

        SpawnVisual(skillManager, burstEffect, skillManager.Position, 0, 0.6f);
        float dashStrength = DashStrength(skillManager);
        Hit(skillManager, Targets.Circle(skillManager.Position, radius, skillManager.transform), HitData(0).Scaled(dashStrength, dashStrength));
        skillManager.GrantInvincibility(vanishTime);
        ApplyToSelf(skillManager, invisible);
    }

    void Consume(SkillManager skillManager)
    {
        primed.Remove(skillManager);
        if (skillManager.Player && skillManager.Player.Buffs) skillManager.Player.Buffs.Clear(this);
    }

    public override void SetCooldown(SkillManager skillManager)
    {
        if (skillManager is null) throw new ArgumentNullException(nameof(skillManager));
        skillManager.SetCooldown(this, Cooldown / Mathf.Max(DashStrength(skillManager), 0.1f));
    }

    float DashStrength(SkillManager skillManager)
    {
        if (skillManager is null) throw new ArgumentNullException(nameof(skillManager));
        return skillManager.Player.DashStrength * dashStrengthMultiplier;
    }
}
