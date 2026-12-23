using UnityEngine;

/// <summary>
/// Barrage (Chained, Physical, Melee): a flurry of quick punches you can throw while moving. Enemies hit stay
/// Stunned until the barrage ends.
/// Damage Stagger Pairs: [0] punch (damage Med, stagger High). The stun is the debuff below (its duration is set here).
/// Clips: BarrageCast (WindupDone), BarrageLoop (Punch, looping), BarrageEnd (Recovery).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Chained/Barrage")]
public class BarrageSO : SkillTomeSO
{
    [SerializeField] string loopClip = "BarrageLoop", endClip = "BarrageEnd";
    [SerializeField] float duration = 2.5f, range = 2f, coneAngle = 100f;
    [Tooltip("The Stunned control debuff asset.")]
    [SerializeField] Debuff stunned;

    const string EndKey = "endTime";

    public override float MaxCastTime => duration + 3f;

    /// <summary>Punches are thrown while moving.</summary>
    public override bool AllowsMovement => true;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.WindupDone:
                skillManager.Set(EndKey, Time.time + duration);
                skillManager.Play(loopClip);
                break;
            case SkillEvents.Punch:
                float end = skillManager.Get(EndKey, Time.time);
                Vector2 aim = MainCamera.MouseWorldPosition() - skillManager.Position;   // follows the mouse while you move
                var targets = Targets.Cone(skillManager.Position, aim.sqrMagnitude > 0 ? aim.normalized : skillManager.AimDirection, range, coneAngle, skillManager.transform);
                Hit(skillManager, targets, HitData(0));
                foreach (Collider2D target in targets)
                    if (stunned && target.TryGetComponent(out DebuffManager debuffs) && !debuffs.HasDebuff(stunned))
                        debuffs.InflictDebuff(stunned, Mathf.Max(end - Time.time, 0.1f), 0);   // lasts until the barrage ends
                if (Time.time >= end) skillManager.Play(endClip);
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
