using UnityEngine;

/// <summary>
/// A debuff that shifts damage by its strength (0.3 = 30%): DamageDown (deals less),
/// Vulnerable (takes more), MagicDefenseDown or PhysicalDefenseDown (takes more from that type).
/// One class, one asset per modifier. Stacks add up.
/// </summary>
[CreateAssetMenu(menuName = "Debuffs/Damage Modifier")]
public class DamageModifierDebuff : Debuff
{
    [SerializeField] DamageModifier modifier;

    public DamageModifier Modifier => modifier;

    public override object Apply(float strength, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.AddDamageModifier(modifier, strength);
        return strength;
    }

    public override void Undo(object state, DebuffManager manager)
    {
        if (manager is null) throw new System.ArgumentNullException(nameof(manager));
        manager.AddDamageModifier(modifier, -(float)state);
    }
}
