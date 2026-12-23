using UnityEngine;

/// <summary>
/// Snipe (Water, Magic, Ranged): 3 charges, each reloading on its own (set Charges = 3, Cooldown = 6 on the asset).
/// Each shot is a fast water bolt that pierces up to 3 targets.
/// Damage Stagger Pairs: [0] hit (damage Low, stagger Med).
/// Clip SnipeCast: Shot, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Snipe")]
public class SnipeSO : SkillTomeSO
{
    [SerializeField] GameObject waterBolt;
    [SerializeField] float speed = 22f, range = 14f, radius = 0.4f;
    [SerializeField] int pierce = 3;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.Shot:
                Fire(skillManager, waterBolt, skillManager.AimDirection, speed, range, pierce: pierce - 1, radius: radius);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject bolt, Collider2D enemy) => Hit(bolt, enemy, HitData(0));
}
