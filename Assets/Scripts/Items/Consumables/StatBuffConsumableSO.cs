using System.Collections;
using UnityEngine;

[CreateAssetMenu(menuName = "Item/Consumable/BuffStat")]
public class StatBuffConsumableSO : ConsumablesSO
{
    [Tooltip("The stat to raise (a StatSO in ScriptableObjects/Enums/Stat).")]
    [SerializeField] StatSO playerStat;
    [SerializeField] BoostType boostType;
    [Tooltip("Flat stats add this much (4 = +4 Attack); percentage stats use fractions (0.25 = +25% move speed).")]
    [SerializeField] float amount;
    [SerializeField] float duration;

    public override void ActivateEffect(HotbarManager hotbarManager)
    {
        if (hotbarManager is null) throw new System.ArgumentNullException(nameof(hotbarManager));
        if (!playerStat) throw new System.InvalidOperationException($"{name}: no stat is assigned.");
        Player player = hotbarManager.GetComponent<Player>();
        player.AddTemporaryBuff(playerStat, amount, duration, boostType);
        if (player.Buffs) player.Buffs.Show(this, Sprite, duration);
    }
}
