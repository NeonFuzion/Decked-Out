using UnityEngine;

/// <summary>
/// Wildfire (Fire, Magic, Ranged): toss a fireball that bursts into a burning area, which spreads.
/// More current Mana = more spreads and more damage.
/// Damage Stagger Pairs: [0] tick (base damage and stagger, status Burned; scaled by Mana).
/// Clip WildfireCast: Toss, Recovery. Burning area: Tick every tickInterval (or from its own clip).
/// </summary>
[CreateAssetMenu(menuName = "SkillTome/Fire/Wildfire")]
public class WildfireSO : SkillTomeSO
{
    [SerializeField] GameObject fireball, burningArea;
    [SerializeField] float speed = 10f, range = 8f, areaRadius = 1.8f, areaDuration = 3f, tickInterval = 0.5f;
    [SerializeField] int maxSpreads = 4;
    [Tooltip("Damage multiplier at full Mana (1 at empty).")]
    [SerializeField] float fullManaMultiplier = 2f;
    [SerializeField] bool timerTicks = true;

    const string PowerKey = "power", SpreadsKey = "spreads";

    public override void HandleEvent(SkillManager sm, string eventName)
    {
        if (sm is null) throw new System.ArgumentNullException(nameof(sm));
        switch (eventName)
        {
            case SkillEvents.Toss:
                SkillObject ball = Fire(sm, fireball, sm.AimDirection, speed, range);
                ball.Kind = "fireball";
                ball.Set(PowerKey, sm.Player.MaxMana > 0 ? sm.Player.CurrentMana / sm.Player.MaxMana : 0f);
                break;
            case SkillEvents.Recovery:
                sm.EndSkill();
                break;
            default:
                base.HandleEvent(sm, eventName);
                break;
        }
    }

    public override void OnObjectImpact(SkillObject obj, Vector2 position)
    {
        if (obj.Kind != "fireball" || !obj.Caster) return;
        float power = obj.Get(PowerKey, 0f);
        SpawnArea(obj.Caster, position, power, Mathf.RoundToInt(power * maxSpreads));
    }

    void SpawnArea(SkillManager sm, Vector2 position, float power, int spreads)
    {
        SkillObject area = SpawnObject(sm, burningArea, position, 0, areaDuration);
        area.Kind = "area";
        area.Radius = areaRadius;
        area.Set(PowerKey, power);
        area.Set(SpreadsKey, spreads);
        if (timerTicks) area.Repeat(SkillEvents.Tick, tickInterval);
    }

    public override void HandleObjectEvent(SkillObject area, string eventName)
    {
        if (area is null) throw new System.ArgumentNullException(nameof(area));
        if (eventName != SkillEvents.Tick) { base.HandleObjectEvent(area, eventName); return; }
        float multiplier = Mathf.Lerp(1, fullManaMultiplier, area.Get(PowerKey, 0f));
        Hit(area, area.TargetsInside(), HitData(0).Scaled(multiplier, multiplier));
    }

    /// <summary>Each area spreads once to a neighbouring spot as it burns out, until no spreads are left.</summary>
    public override void OnObjectExpired(SkillObject area)
    {
        if (area is null) throw new System.ArgumentNullException(nameof(area));
        int spreads = area.Get(SpreadsKey, 0);
        if (area.Kind == "area" && spreads > 0 && area.Caster)
        {
            Vector2 next = area.Position + Random.insideUnitCircle.normalized * areaRadius * 1.5f;
            SpawnArea(area.Caster, next, area.Get(PowerKey, 0f), spreads - 1);
        }
        area.Release();
    }
}
