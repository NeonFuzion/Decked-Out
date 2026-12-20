using UnityEngine;

/// <summary>
/// Tsunami (Water, Physical, Melee): a large wave in front of you that moves forward a short distance, knocking enemies back.
/// Damage Stagger Pairs: [0] hit (damage Med, stagger Med, knockback Med).
/// Clip TsunamiCast: WaveRises, Recovery.
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Water/Tsunami")]
public class TsunamiSO : SkillTomeSO
{
    [SerializeField] GameObject largeWave;
    [SerializeField] float width = 4f, depth = 1.5f, speed = 6f, travel = 4f;

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.WaveRises:
                SkillObject wave = SpawnObject(sm, largeWave, FrontOfSelf(sm, 1f), AimAngle(sm), travel / speed);
                wave.Kind = "wave";
                wave.Direction = sm.AimDirection;
                wave.Speed = speed;
                wave.BoxSize = new Vector2(width, depth);
                wave.ContactHits = true;
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectHit(SkillObject wave, Collider2D enemy) => Hit(wave, enemy, HitData(0));
}
