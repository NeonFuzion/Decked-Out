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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.CoilPlanted:
                Vector2 toAim = Vector2.ClampMagnitude(skillManager.AimPoint - skillManager.Position, maxPlaceDistance);
                SkillObject coil = SpawnObject(skillManager, teslaCoil, skillManager.Position + toAim, 0, duration);
                coil.IsSummon = true;   // its hits use the Summon Damage Bonus stat
                coil.Kind = "coil";
                if (timerZaps) coil.Repeat(SkillEvents.Zap, zapInterval);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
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
