using System;
using UnityEngine;

/// <summary>
/// Fortify (Earth, Physical, Support): heavy armor that raises defense but slows you; when it expires it bursts,
/// damaging and staggering enemies around you. The cast ends right away; the armor stays.
/// Damage Stagger Pairs: [0] burst (damage Low, stagger Med).
/// Clip FortifyCast: ArmorForms, Recovery. Armor clip FortifyBurst: ArmorExplodes (without art it bursts at once).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Earth/Fortify")]
public class FortifySO : SkillTomeSO
{
    [SerializeField] GameObject earthArmor;
    [SerializeField] string burstClip = "FortifyBurst";
    [SerializeField] float duration = 5f, defenseBonus = 1.75f, moveSpeedPenalty = -0.5f, burstRadius = 3f;
    [Tooltip("Upgrade A: dealing damage extends the armor, up to maxDuration in total.")]
    [SerializeField] bool upgradeA;
    [SerializeField] float extendPerHit = 0.5f, maxDuration = 45f;
    [Tooltip("Upgrade B: press the skill again to burst early, with a bigger, harder-staggering burst.")]
    [SerializeField] bool upgradeB;
    [SerializeField] float earlyRadiusBonus = 1.5f, earlyStaggerBonus = 1.5f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.ArmorForms:
                SkillObject old = FindObject(skillManager, "armor");
                if (old) old.Release();
                SpawnArmor(skillManager);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    void SpawnArmor(SkillManager skillManager)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        SkillObject armor = SpawnObject(skillManager, earthArmor, skillManager.Position, 0, duration);
        armor.Kind = "armor";
        armor.FollowCaster = true;

        StatBoost defense = BuffWhile(skillManager, skillManager.Player.Stats.Defense, defenseBonus);
        StatBoost slow = BuffWhile(skillManager, skillManager.Player.Stats.MoveSpeed, moveSpeedPenalty);

        Action<AttackData, HitResult> extend = null;
        if (upgradeA)
        {
            extend = (_, _) =>
            {
                if (armor.IsReleased || armor.Has("bursting")) return;
                float total = armor.Age + armor.TimeLeft + extendPerHit;
                if (total <= maxDuration) armor.AddLifetime(extendPerHit);
            };
            skillManager.Player.DamageDealt += extend;
        }

        armor.Released += _ =>
        {
            RemoveBuff(skillManager, defense);
            RemoveBuff(skillManager, slow);
            if (extend != null) skillManager.Player.DamageDealt -= extend;
        };
    }

    public override void OnObjectExpired(SkillObject armor) => StartBurst(armor);

    void StartBurst(SkillObject armor)
    {
        if (armor is null) throw new System.ArgumentNullException(nameof(armor));
        if (armor.Has("bursting")) return;
        armor.Set("bursting", true);
        PlayOrRun(armor, burstClip, SkillEvents.ArmorExplodes);
    }

    public override void HandleObjectEvent(SkillObject armor, string eventName)
    {
        if (armor is null) throw new System.ArgumentNullException(nameof(armor));
        if (eventName != SkillEvents.ArmorExplodes) { base.HandleObjectEvent(armor, eventName); return; }

        bool early = armor.Flag("cancelledEarly");
        AttackBaseData burst = early ? HitData(0).Scaled(1, earlyStaggerBonus) : HitData(0);   // copy, tome data unchanged
        float radius = early ? burstRadius * earlyRadiusBonus : burstRadius;
        Hit(armor, Targets.Circle(armor.Position, radius, armor.Caster ? armor.Caster.transform : null), burst);
        armor.Release();
    }

    public override bool HandleExtraInput(SkillManager skillManager, int slot)
    {
        if (!upgradeB) return false;
        SkillObject armor = FindObject(skillManager, "armor");
        if (!armor || armor.Has("bursting")) return false;
        armor.Set("cancelledEarly", true);
        StartBurst(armor);
        return true;
    }
}
