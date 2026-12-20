using System.Collections;
using System.Threading;
using UnityEngine;

[CreateAssetMenu(menuName = "Item/Consumable/PassiveHealing")]
public class PassiveHealing : ConsumablesSO
{
    [SerializeField] float tickCooldown;
    [SerializeField] int tickCount, healAmount;

    Health healthScript;
    HotbarManager hotbarManager;

    public override void ActivateEffect(HotbarManager hotbarManager)
    {
        if (hotbarManager is null) throw new System.ArgumentNullException(nameof(hotbarManager));
        this.hotbarManager = hotbarManager;

        healthScript = hotbarManager.GetComponent<Health>();
        hotbarManager.RunCoroutine(HealCoroutine(tickCount));
    }

    IEnumerator HealCoroutine(int remainingTicks)
    {
        yield return new WaitForSeconds(tickCooldown);
        healthScript.Heal(healAmount);
        
        if (remainingTicks == 0) yield break;
        hotbarManager.RunCoroutine(HealCoroutine(remainingTicks - 1));
    }
}
