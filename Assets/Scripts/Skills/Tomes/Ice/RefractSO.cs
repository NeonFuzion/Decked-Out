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
        SkillObject armor = SpawnObject(skillManager, iceArmor, skillManager.Position, 0, armorDuration);
        armor.Kind = "armor";
        armor.FollowCaster = true;
        armor.Set("durability", durability);

        StatBoost magic = BuffWhile(skillManager, skillManager.Player.Stats.MagicProtection, magicProtection);
        StatBoost physical = BuffWhile(skillManager, skillManager.Player.Stats.PhysicalProtection, physicalProtection);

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
        skillManager.AddIncomingHitRule(rule);

        armor.Released += _ =>
        {
            skillManager.RemoveIncomingHitRule(rule);
            RemoveBuff(skillManager, magic);
            RemoveBuff(skillManager, physical);
        };
    }

    public override void HandleObjectEvent(SkillObject skillObject, string eventName)
    {
        if (skillObject is null) throw new System.ArgumentNullException(nameof(skillObject));
        if (eventName == SkillEvents.ArmorShatters) skillObject.Release();
        else base.HandleObjectEvent(skillObject, eventName);
    }
}
