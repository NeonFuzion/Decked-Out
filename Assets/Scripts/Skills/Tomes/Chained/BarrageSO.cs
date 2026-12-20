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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.WindupDone:
                sm.Set(EndKey, Time.time + duration);
                sm.Play(loopClip);
                break;
            case SkillEvents.Punch:
                float end = sm.Get(EndKey, Time.time);
                Vector2 aim = MainCamera.MouseWorldPosition() - sm.Position;   // follows the mouse while you move
                var targets = Targets.Cone(sm.Position, aim.sqrMagnitude > 0 ? aim.normalized : sm.AimDirection, range, coneAngle, sm.transform);
                Hit(sm, targets, HitData(0));
                foreach (Collider2D t in targets)
                    if (stunned && t.TryGetComponent(out DebuffManager dm) && !dm.HasDebuff(stunned))
                        dm.InflictDebuff(stunned, Mathf.Max(end - Time.time, 0.1f), 0);   // lasts until the barrage ends
                if (Time.time >= end) sm.Play(endClip);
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
