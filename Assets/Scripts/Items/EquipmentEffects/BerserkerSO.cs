using UnityEngine;

[CreateAssetMenu(fileName = "Berserker", menuName = "EquipmentEffect/Berserker")]
public class BerserkerSO : PassiveEffectSO
{
    [SerializeField] float attackBoost, duration;

    public float AttackBoost { get => attackBoost; }
    public float Duration { get => duration; }

    public override PassiveEffect Initialize(GameObject player, EquipmentEffectsManager equipmentEffectsManager)
    {
        Berserker berserker = new (this, player, equipmentEffectsManager);
        return berserker;
    }
}

public class Berserker : PassiveEffect
{
    BerserkerSO data;
    Player playerScript;
    EffectState effectState;

    public Berserker(BerserkerSO berserkerSO, GameObject player, EquipmentEffectsManager equipmentEffectsManager) : base (player, equipmentEffectsManager)
    {
        if (player is null) throw new System.ArgumentNullException(nameof(player));
        if (equipmentEffectsManager is null) throw new System.ArgumentNullException(nameof(equipmentEffectsManager));
        data = berserkerSO;

        effectState = EffectState.Idle;
        playerScript = player.GetComponent<Player>();
        equipmentEffectsManager.OnKill.AddListener(ActivateEffect);
    }

    void ActivateEffect()
    {
        if (effectState != EffectState.Idle) return;
        effectState = EffectState.Active;
        playerScript.IncrementStat(playerScript.Stats.Attack, data.AttackBoost, BoostType.Percentage);
        equipmentEffectsManager.AddTimerPair(DeactivateEffect, data.Duration, this);
    }

    void DeactivateEffect()
    {
        if (effectState != EffectState.Active) return;
        effectState = EffectState.Idle;
        playerScript.IncrementStat(playerScript.Stats.Attack, -data.AttackBoost, BoostType.Percentage);
    }

    enum EffectState { Idle, Active }
}