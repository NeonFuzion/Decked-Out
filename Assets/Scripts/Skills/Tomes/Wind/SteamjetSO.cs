using UnityEngine;

/// <summary>
/// Steamjet (Wind, Magic, Ranged): a long cone of pressurized steam that can burn, blasting you back from the recoil.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger High). The burn (with its chance) is set below.
/// Clip SteamjetCast: SteamBlast, Recoil, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Wind/Steamjet")]
public class SteamjetSO : SkillTomeSO
{
    [SerializeField] GameObject steamEffect;
    [SerializeField] float range = 7f, coneAngle = 45f, recoilForce = 12f;
    [SerializeField] DebuffData burn;
    [Range(0, 1)] [SerializeField] float burnChance = 0.35f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.SteamBlast:
                SpawnVisual(skillManager, steamEffect, skillManager.Position, AimAngle(skillManager), 0.8f);
                var targets = Targets.Cone(skillManager.Position, skillManager.AimDirection, range, coneAngle, skillManager.transform);
                Hit(skillManager, targets, HitData(0));
                foreach (Collider2D target in targets) if (Random.value < burnChance) Apply(target, burn);
                break;
            case SkillEvents.Recoil:
                skillManager.OverrideMovement(true);
                if (skillManager.Movement) skillManager.Movement.ApplyKnockback(skillManager.Position + skillManager.AimDirection, recoilForce);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }
}
