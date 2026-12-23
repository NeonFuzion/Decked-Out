using UnityEngine;

/// <summary>
/// An amount of one stat: an armor substat, a buff, an equipment bonus. Kinds of stat are StatSO assets
/// (see StatRegistrySO); percentage stats are fractions (0.2 = +20%).
/// </summary>
[System.Serializable]
public class StatBoost
{
    [SerializeField] StatSO stat;
    [SerializeField] float amount;

    public StatBoost(StatSO stat, float amount)
    {
        if (!stat) throw new System.ArgumentNullException(nameof(stat));
        this.stat = stat;
        this.amount = amount;
    }

    public void ChangeAmount(float amount) => this.amount += amount;
    public void SetAmount(float amount) => this.amount = amount;

    public StatSO Stat { get => stat; }
    public float Amount { get => amount; }

    public override string ToString() => stat ? $"{stat} +{stat.FormatAmount(amount)}" : "";
}
