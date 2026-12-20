using UnityEngine;

/// <summary>
/// Curse (Haunted, Magic, Support): +50% damage while it rapidly drains your Mana and HP. Ends when either falls to 25%.
/// The cast ends right away (an aura stays), so you can attack while cursed.
/// Clip CurseCast: CurseTakesHold, Recovery. Aura: DrainTick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Haunted/Curse")]
public class CurseSO : SkillTomeSO
{
    [SerializeField] GameObject curseAura;
    [SerializeField] float damageBonus = 0.5f, tickInterval = 0.5f, manaPerTick = 4f;
    [SerializeField] int hpPerTick = 3;
    [Range(0, 1)] [SerializeField] float stopAtShare = 0.25f;
    [SerializeField] bool timerTicks = true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.CurseTakesHold:
                SkillObject old = FindObject(sm, "aura");
                if (old) old.Release();
                SkillObject aura = SpawnObject(sm, curseAura, sm.Position);
                aura.Kind = "aura";
                aura.FollowCaster = true;
                StatBoost bonus = BuffWhile(sm, PlayerStat.DamageBonus, damageBonus);
                aura.Released += _ => RemoveBuff(sm, bonus);
                if (timerTicks) aura.Repeat(SkillEvents.DrainTick, tickInterval);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject aura, string eventName)
    {
        if (aura is null) throw new System.ArgumentNullException(nameof(aura));
        if (eventName != SkillEvents.DrainTick) { base.HandleObjectEvent(aura, eventName); return; }
        SkillManager sm = aura.Caster;
        if (!sm) { aura.Release(); return; }

        Player player = sm.Player;
        player.ConsumeResource(CombatResource.Mana, Mathf.Min(manaPerTick, player.CurrentMana));
        if (sm.TryGetComponent(out Health health)) health.LoseHealth(hpPerTick);

        bool lowMana = player.CurrentMana <= player.MaxMana * stopAtShare;
        bool lowHealth = health && health.HP <= health.MaxHP * stopAtShare;
        if (lowMana || lowHealth) aura.Release();
    }
}
