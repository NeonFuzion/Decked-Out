using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ItemFocus : MonoBehaviour
{
    [Tooltip("Shows the hovered item's card (ScriptableObjects/Events/FocusItem).")]
    [SerializeField] ItemStackEventChannelSO focusItem;
    [Tooltip("Hides the card (ScriptableObjects/Events/UnfocusItem).")]
    [SerializeField] VoidEventChannelSO unfocusItem;
    [SerializeField] RectTransform rectTransform;
    [SerializeField] TextMeshProUGUI focusName, focusType, focusAmount, focusMainStats, focusSubStats, focusDescription, focusAbility;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        rectTransform.GetComponent<Image>().raycastTarget = false;

        // Subscribed for the object's whole life: the card hides itself between hovers.
        focusItem.Subscribe(DisplayItemStats);
        unfocusItem.Subscribe(HideFocus);
    }

    void OnDestroy()
    {
        if (focusItem) focusItem.Unsubscribe(DisplayItemStats);
        if (unfocusItem) unfocusItem.Unsubscribe(HideFocus);
    }

    void HideFocus()
    {
        rectTransform.gameObject.SetActive(false);
    }

    // Update is called once per frame
    void Update()
    {
        rectTransform.position = MainCamera.MouseWorldPosition();
    }

    void ResizeTooltip()
    {
        VerticalLayoutGroup verticalLayoutGroup = rectTransform.GetComponent<VerticalLayoutGroup>();
        
        RectOffset padding = verticalLayoutGroup.padding;
        float height = padding.bottom + padding.top;
        for (int i = 0; i < rectTransform.childCount; i++)
        {
            RectTransform child = (RectTransform)rectTransform.GetChild(i);

            if (!child.gameObject.activeInHierarchy) continue;
            TextMeshProUGUI textMeshPro = child.GetComponent<TextMeshProUGUI>();
            if (!textMeshPro) textMeshPro = child.GetChild(0).GetComponent<TextMeshProUGUI>();
            textMeshPro.ForceMeshUpdate();

            float childHeight = textMeshPro.GetRenderedValues(false).y;
            height += childHeight;
            child.sizeDelta = new (child.sizeDelta.x, childHeight);
            
            if (i == 0) continue;
            height += verticalLayoutGroup.spacing;
        }

        rectTransform.sizeDelta = new (rectTransform.rect.width, height);
    }

    void ProcessArmor(ArmorSO armor)
    {
        if (!armor) return;
        focusType.SetText("Armor");
        focusMainStats.gameObject.SetActive(true);
        focusMainStats.SetText($"Defense: {armor.Defense}");

        if (armor.PassiveEffectSO)
        {
            focusAbility.gameObject.SetActive(true);
            focusAbility.SetText($"<i>{armor.PassiveEffectSO.Name}</i>\n{armor.PassiveEffectSO.Description}");
        }

        if (armor.Substats.Length > 0)
        {
            focusSubStats.gameObject.SetActive(true);
            focusSubStats.SetText(string.Join("\n", armor.Substats.Select(stat => stat.ToString())));
        }
    }

    void ProcessSkillTome(SkillTomeSO skillTome)
    {
        if (!skillTome) return;
        if (skillTome.DamageStaggerPairs.Length > 0)
        {
            int maxDamage = skillTome.DamageStaggerPairs.Max(pair => pair.Damage);
            int minDamage = skillTome.DamageStaggerPairs.Min(pair => pair.Damage);
            string text = maxDamage == minDamage ? maxDamage + "" : $"{minDamage} ~ {maxDamage}";
            focusMainStats.SetText($"Damage: {text}");
        }

        focusMainStats.gameObject.SetActive(true);
        focusSubStats.gameObject.SetActive(true);

        focusType.SetText("Skill Tome");
        focusSubStats.SetText($"Cost: {skillTome.ResourceCost} {skillTome.CombatResource}<br>Cooldown: {skillTome.Cooldown} sec.");
    }

    void ProcessConsumable(ConsumablesSO consumablesSO)
    {
        if (!consumablesSO) return;
        focusMainStats.gameObject.SetActive(true);
        
        focusType.SetText("Consumable");
        focusMainStats.SetText($"Cooldown: {consumablesSO.Cooldown}");
    }

    public void DisplayItemStats(ItemStack itemInstance)
    {
        if (itemInstance is null) throw new System.ArgumentNullException(nameof(itemInstance));
        int amount = itemInstance.Amount;
        ItemSO item = itemInstance.Item.ItemSO;
        Update();
        rectTransform.gameObject.SetActive(true);
        
        focusName.SetText(item.ItemName);
        focusType.SetText("Item");
        focusDescription.SetText(item.Description);

        if (amount > 0) focusAmount.SetText($"Owned: {amount}");
        else focusAmount.gameObject.SetActive(false);

        focusMainStats.gameObject.SetActive(false);
        focusSubStats.gameObject.SetActive(false);
        focusAbility.gameObject.SetActive(false);

        ProcessArmor(item as ArmorSO);
        ProcessSkillTome(item as SkillTomeSO);
        ProcessConsumable(item as ConsumablesSO);

        ResizeTooltip();
    }
}
