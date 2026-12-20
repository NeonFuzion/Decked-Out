using UnityEngine;

/// <summary>
/// Tesla Coil (Lightning, Magic, Ranged): plant a coil at the cursor that zaps the nearest enemy at a steady rate.
/// Damage Stagger Pairs: [0] zap (damage Low, stagger Med, status Electrocuted).
/// Clip TeslaCoilCast: CoilPlanted, Recovery. Coil: Zap every zapInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Lightning/Tesla Coil")]
public class TeslaCoilSO : SkillTomeSO
{
    [SerializeField] GameObject teslaCoil, zapEffect;
    [SerializeField] float duration = 6f, zapInterval = 0.8f, zapRange = 4.5f, maxPlaceDistance = 10f;
    [SerializeField] bool timerZaps = true;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.CoilPlanted:
                Vector2 toAim = Vector2.ClampMagnitude(sm.AimPoint - sm.Position, maxPlaceDistance);
                SkillObject coil = SpawnObject(sm, teslaCoil, sm.Position + toAim, 0, duration);
                coil.Kind = "coil";
                if (timerZaps) coil.Repeat(SkillEvents.Zap, zapInterval);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void HandleObjectEvent(SkillObject coil, string eventName)
    {
        if (coil is null) throw new System.ArgumentNullException(nameof(coil));
        if (eventName != SkillEvents.Zap) { base.HandleObjectEvent(coil, eventName); return; }
        var nearest = Targets.Nearest(coil.Position, 1, zapRange, coil.Caster ? coil.Caster.transform : null);
        if (nearest.Count == 0) return;
        if (zapEffect && coil.Caster) SpawnVisual(coil.Caster, zapEffect, nearest[0].transform.position, 0, 0.3f);
        Hit(coil, nearest, HitData(0));
    }
}
