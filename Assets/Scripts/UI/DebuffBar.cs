using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>The row of debuff icons on an enemy's status bar. Icons come from the pool set with SetIconPool.</summary>
public class DebuffBar : MonoBehaviour
{
    [SerializeField] Transform debuffBarParent;
    [SerializeField] GameObject debuffIconPrefab;

    readonly Dictionary<Debuff, GameObject> icons = new ();
    DebuffIconObjectPool iconPool;

    /// <summary>The pool icons come from and go back to. Set by StatusBar when its pool creates it.</summary>
    public void SetIconPool(DebuffIconObjectPool iconPool)
    {
        if (!iconPool) throw new System.ArgumentNullException(nameof(iconPool));
        this.iconPool = iconPool;
    }

    /// <summary>Returns every icon to the pool. Called when the bar is reused or goes back to its pool.</summary>
    public void Clear()
    {
        foreach (GameObject icon in icons.Values)
            if (icon && iconPool) iconPool.ReturnItem(icon);
        icons.Clear();
    }

    /// <summary>Shows the debuffs a target already has (a bar attached mid-fight starts in sync).</summary>
    public void Sync(DebuffManager debuffs)
    {
        Clear();
        if (!debuffs) return;
        foreach (Debuff debuff in new List<Debuff>(debuffs.ActiveDebuffs))
            IncrementDebuff(debuff, debuffs.GetStackCount(debuff));
    }

    public void IncrementDebuff(Debuff debuff, int stackCount)
    {
        if (!debuff || !iconPool) return;
        if (stackCount > 0)
        {
            GameObject icon;
            if (icons.TryGetValue(debuff, out icon) && icon && icon.activeSelf)
            {
                // still ours
            }
            else
            {
                icon = iconPool.RetrieveItem();
                icons[debuff] = icon;
                icon.SetActive(true);

                icon.GetComponentInChildren<Image>().sprite = debuff.Sprite;
                icon.transform.SetParent(debuffBarParent, false);
                icon.transform.localScale = Vector3.one;
            }
            icon.GetComponentInChildren<TextMeshProUGUI>().text = stackCount.ToString();
        }
        else if (icons.Remove(debuff, out GameObject icon) && icon)
        {
            iconPool.ReturnItem(icon);
        }
    }
}
