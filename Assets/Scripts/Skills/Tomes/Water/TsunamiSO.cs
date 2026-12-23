using UnityEngine;

/// <summary>
/// Tsunami (Water, Physical, Melee): a large wave in front of you that moves forward a short distance, knocking enemies back.
/// Disruption Attack: Weakened (eroded) enemies are battered harder: bonus damage, and the wave throws them further.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Med, knockback Med).
/// Clip TsunamiCast: WaveRises, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Tsunami")]
public class TsunamiSO : DisruptionAttackSO
{
    [SerializeField] GameObject largeWave;
    [SerializeField] Debuff weakened;
    [Tooltip("Bonus damage against Weakened enemies (0.5 = +50%), scaled by Disruption Affinity.")]
    [SerializeField] float batterBonus = 0.5f;
    [Tooltip("Knockback multiplier against Weakened enemies (not scaled).")]
    [SerializeField] float weakenedKnockback = 1.5f;
    [SerializeField] float width = 4f, depth = 1.5f, speed = 6f, travel = 4f;

    public override void HandleEvent(SkillManager skillManager, string eventName)
    {
        if (skillManager is null) throw new System.ArgumentNullException(nameof(skillManager));
        switch (eventName)
        {
            case SkillEvents.WaveRises:
                SkillObject wave = SpawnObject(skillManager, largeWave, FrontOfSelf(skillManager, 1f), AimAngle(skillManager), travel / speed);
                wave.Kind = "wave";
                wave.Direction = skillManager.AimDirection;
                wave.Speed = speed;
                wave.BoxSize = new Vector2(width, depth);
                wave.ContactHits = true;
                break;
            case SkillEvents.Recovery:
                skillManager.EndSkill();
                break;
            default:
                base.HandleEvent(skillManager, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject wave, Collider2D enemy)
    {
        if (!wave || !wave.Caster || !Has(enemy, weakened)) { Hit(wave, enemy, HitData(0)); return; }
        AttackBaseData hit = WithReaction(wave.Caster, HitData(0), batterBonus);
        Hit(wave, enemy, new AttackBaseData(hit.Damage, hit.Stagger, hit.Knockback * weakenedKnockback, hit.DebuffData));
    }
}
