using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pool of debuff icons for enemy status bars. StatusBarObjectPool holds a reference to it and hands it to each bar
/// it creates (StatusBar.SetIconPool → DebuffBar).
/// </summary>
public class DebuffIconObjectPool : MonoBehaviour
{
    [SerializeField] int startingAmount = 20;
    [SerializeField] Transform poolParent;
    [SerializeField] GameObject PrefabDebuffIcon;

    List<GameObject> items;

    void Awake()
    {
        items = new ();
        for (int i = 0; i < startingAmount; i++)
        {
            CreateNewIcon();
        }
    }

    GameObject CreateNewIcon()
    {
        GameObject icon = Instantiate(PrefabDebuffIcon, poolParent);
        icon.SetActive(false);
        items.Add(icon);
        return icon;
    }

    public GameObject RetrieveItem()
    {
        GameObject item = items.Find(item => item && !item.activeSelf) ?? CreateNewIcon();   // a free (inactive) icon
        item.SetActive(true);
        return item;
    }

    public void ReturnItem(GameObject item)
    {
        if (item is null) throw new System.ArgumentNullException(nameof(item));
        item.SetActive(false);
        item.transform.SetParent(poolParent, false);   // back under the pool, not left on a bar that may be reused
    }
}
