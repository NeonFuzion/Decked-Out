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

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Shot:
                Fire(sm, waterBolt, sm.AimDirection, speed, range, pierce: pierce - 1, radius: radius);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject bolt, Collider2D enemy) => Hit(bolt, enemy, HitData(0));
}
