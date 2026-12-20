using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Vanish (Wind, Magic, Support): every dash bursts wind around you, then you vanish briefly (i-frames + Invisible).
/// Triggered by dashing, not by the skill key. Cooldown and damage scale with dash strength.
/// Damage Stagger Pairs: [0] burst (damage scales with dash strength). No clip: it runs during the dash.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Vanish")]
public class VanishSO : SkillTomeSO
{
    [SerializeField] GameObject burstEffect;
    [SerializeField] float radius = 2.5f, vanishTime = 0.4f;
    [Tooltip("Multiplies the character's dash strength (Character.DashStrength).")]
    [SerializeField] float dashStrengthMultiplier = 1f;
    [SerializeField] DebuffData invisible;

    [NonSerialized] readonly Dictionary<HotbarManager, Action> listeners = new ();
    [NonSerialized] bool triggeredByDash;

    public override bool IsInstant => true;

    /// <summary>Only fires from a dash; pressing the key does nothing.</summary>
    public override bool CanStart(SkillManager sm) => triggeredByDash;

    public override void OnEquipped(HotbarManager hotbar, int slot)
    {
        if (!hotbar.Player || listeners.ContainsKey(hotbar)) return;
        Action onDash = () =>
        {
            triggeredByDash = true;
            hotbar.TryCastInstant(slot);
            triggeredByDash = false;
        };
        listeners[hotbar] = onDash;
        hotbar.Player.Dashed += onDash;
    }

    public override void OnUnequipped(HotbarManager hotbar, int slot)
    {
        if (hotbar is null) throw new System.ArgumentNullException(nameof(hotbar));
        if (!listeners.TryGetValue(hotbar, out Action onDash)) return;
        if (hotbar.Player) hotbar.Player.Dashed -= onDash;
        listeners.Remove(hotbar);
    }

    public override void CastInstant(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        SpawnVisual(sm, burstEffect, sm.Position, 0, 0.6f);
        float dashStrength = DashStrength(sm);
        Hit(sm, Targets.Circle(sm.Position, radius, sm.transform), HitData(0).Scaled(dashStrength, dashStrength));
        sm.GrantInvincibility(vanishTime);
        ApplyToSelf(sm, invisible);
    }

    public override void SetCooldown(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        sm.SetCooldown(this, Cooldown / Mathf.Max(DashStrength(sm), 0.1f));
    }

    float DashStrength(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        return sm.Player.DashStrength * dashStrengthMultiplier;
    }
}
