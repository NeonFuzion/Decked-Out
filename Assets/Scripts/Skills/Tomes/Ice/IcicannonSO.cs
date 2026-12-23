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

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.IcicleLaunches:
                Fire(skillManager, icicle, skillManager.AimDirection, speed, range, pierce: -1, radius: radius);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject skillObject, Collider2D enemy)
    {
        if (skillObject is null) throw new System.ArgumentNullException(nameof(skillObject));
        int count = skillObject.Get(HitCountKey, 0);
        skillObject.Set(HitCountKey, count + 1);
        Hit(skillObject, enemy, HitData(count == 0 ? 0 : 1));
        if (upgradeA) Apply(enemy, slow);
    }
}
