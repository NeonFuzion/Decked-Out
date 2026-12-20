using UnityEngine;

/// <summary>
/// Refract (Ice, Physical, Support): ice armor that strongly resists magic damage but breaks quickly under physical hits.
/// The cast ends right away; the armor stays. Clip RefractCast: ArmorForms, Recovery.
/// Armor clip RefractBreak: ArmorShatters (without art, the armor breaks at once).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Refract")]
public class RefractSO : SkillTomeSO
{
    [SerializeField] GameObject iceArmor;
    [SerializeField] string breakClip = "RefractBreak";
    [SerializeField] float armorDuration = 12f, magicProtection = 0.6f, physicalProtection = 0.1f;
    [Tooltip("Armor points, and how many each physical hit removes.")]
    [SerializeField] int durability = 3, durabilityLossPerPhysicalHit = 1;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.ArmorForms:
                SkillObject old = FindObject(sm, "armor");
                if (old) old.Release();
                SpawnArmor(sm);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    void SpawnArmor(SkillManager sm)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        SkillObject armor = SpawnObject(sm, iceArmor, sm.Position, 0, armorDuration);
        armor.Kind = "armor";
        armor.FollowCaster = true;
        armor.Set("durability", durability);

        StatBoost magic = BuffWhile(sm, PlayerStat.MagicProtection, magicProtection);
        StatBoost physical = BuffWhile(sm, PlayerStat.PhysicalProtection, physicalProtection);

        SkillManager.IncomingHitRule rule = (ref AttackData hit) =>
        {
            if (hit.AttackType != AttackType.Physical || armor.IsReleased || armor.Has("breaking")) return true;
            int left = armor.Get("durability", 0) - durabilityLossPerPhysicalHit;
            armor.Set("durability", left);
            if (left <= 0)
            {
                armor.Set("breaking", true);
                PlayOrRun(armor, breakClip, SkillEvents.ArmorShatters);
            }
            return true;
        };
        sm.AddIncomingHitRule(rule);

        armor.Released += _ =>
        {
            sm.RemoveIncomingHitRule(rule);
            RemoveBuff(sm, magic);
            RemoveBuff(sm, physical);
        };
    }

    public override void HandleObjectEvent(SkillObject obj, string eventName)
    {
        if (obj is null) throw new System.ArgumentNullException(nameof(obj));
        if (eventName == SkillEvents.ArmorShatters) obj.Release();
        else base.HandleObjectEvent(obj, eventName);
    }
}
