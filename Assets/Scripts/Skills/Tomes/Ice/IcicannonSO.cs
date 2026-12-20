using UnityEngine;

/// <summary>
/// Icicannon (Ice, Magic, Ranged): a large icicle that pierces everything in a line, heavily staggering the first target.
/// Damage Stagger Pairs: [0] first target (damage Med, stagger VeryHigh), [1] later targets (damage Med, stagger High).
/// Clip IcicannonCast: IcicleLaunches, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Ice/Icicannon")]
public class IcicannonSO : SkillTomeSO
{
    [SerializeField] GameObject icicle;
    [SerializeField] float speed = 16f, range = 12f, radius = 0.6f;
    [Tooltip("Upgrade A: slow every enemy hit.")]
    [SerializeField] bool upgradeA;
    [SerializeField] DebuffData slow;

    const string HitCountKey = "hits";

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.IcicleLaunches:
                Fire(sm, icicle, sm.AimDirection, speed, range, pierce: -1, radius: radius);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject obj, Collider2D enemy)
    {
        if (obj is null) throw new System.ArgumentNullException(nameof(obj));
        int count = obj.Get(HitCountKey, 0);
        obj.Set(HitCountKey, count + 1);
        Hit(obj, enemy, HitData(count == 0 ? 0 : 1));
        if (upgradeA) Apply(enemy, slow);
    }
}
