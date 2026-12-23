using UnityEngine;

/// <summary>
/// Eruption (Fire, Physical, Ranged): a wide wave of molten slag sweeps forward. Afterwards you are Vulnerable and
/// slower to move and attack for a short time.
/// Damage Stagger Pairs: [0] hit (damage VeryHigh, stagger Med).
/// Clip EruptionCast: SlagWaveReleased, Exhaustion, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Eruption")]
public class EruptionSO : SkillTomeSO
{
    [SerializeField] GameObject slagWave;
    [SerializeField] float width = 6f, depth = 1.5f, speed = 8f, range = 8f;
    [SerializeField] DebuffData vulnerable;
    [SerializeField] float exhaustionTime = 3f, moveSpeedPenalty = -0.3f, attackSpeedPenalty = -0.3f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.SlagWaveReleased:
                SkillObject wave = SpawnObject(skillManager, slagWave, FrontOfSelf(skillManager, 1f), AimAngle(skillManager), range / speed);
                wave.Kind = "wave";
                wave.Direction = skillManager.AimDirection;
                wave.Speed = speed;
                wave.BoxSize = new Vector2(width, depth);
                wave.ContactHits = true;
                break;
            case SkillEvents.Exhaustion:
                ApplyToSelf(skillManager, vulnerable);
                Buff(skillManager, skillManager.Player.Stats.MoveSpeed, moveSpeedPenalty, exhaustionTime);
                Buff(skillManager, skillManager.Player.Stats.AttackSpeed, attackSpeedPenalty, exhaustionTime);
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject wave, Collider2D enemy) => Hit(wave, enemy, HitData(0));
}
