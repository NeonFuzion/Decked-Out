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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.SteamBlast:
                SpawnVisual(sm, steamEffect, sm.Position, AimAngle(sm), 0.8f);
                var targets = Targets.Cone(sm.Position, sm.AimDirection, range, coneAngle, sm.transform);
                Hit(sm, targets, HitData(0));
                foreach (Collider2D t in targets) if (Random.value < burnChance) Apply(t, burn);
                break;
            case SkillEvents.Recoil:
                sm.OverrideMovement(true);
                if (sm.Movement) sm.Movement.ApplyKnockback(sm.Position + sm.AimDirection, recoilForce);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }
}
