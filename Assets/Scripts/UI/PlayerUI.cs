using UnityEngine;
using UnityEngine.UI;

public class PlayerUI : MonoBehaviour
{
    [Tooltip("Redraws the hotbar and skill bar (ScriptableObjects/Events/InventoryUpdated).")]
    [SerializeField] VoidEventChannelSO inventoryUpdated;
    [SerializeField] RectTransform highlight, hotbarParent, skillBarParent;
    [SerializeField] Image manaBar;
    [Tooltip("Optional: the player's buff row. Left empty, one is made under the mana bar's group (health, mana, dash).")]
    [SerializeField] BuffBar buffBar;
    [Tooltip("The player's Inventory in this scene: the hotbar and skill bar show what it holds.")]
    [SerializeField] Inventory inventory;

    HotbarSlot[] hotbarSlots;
    SkillSlot[] skillBarSlots;

    void Awake()
    {
        if (!inventory) throw new System.InvalidOperationException($"{name}: Inventory is not assigned (run Tools/Decked-Out/Migrate Enums To Assets).");
        hotbarSlots = hotbarParent.GetComponentsInChildren<HotbarSlot>();
        skillBarSlots = skillBarParent.GetComponentsInChildren<SkillSlot>();

        inventoryUpdated.Subscribe(UpdateHotbar);
    }

    void OnDestroy()
    {
        if (inventoryUpdated) inventoryUpdated.Unsubscribe(UpdateHotbar);
    }

    void Start()
    {
        if (!buffBar && manaBar) buffBar = BuffBar.CreateBelow(ResourceGroup());
        Player player = inventory.GetComponent<Player>();
        if (buffBar && player) buffBar.Bind(player.Buffs);
    }

    public void UpdateHotbarIndex(int index)
    {
        int tempIndex = Mathf.Clamp(index, 0, 3);
        HotbarSlot slot = hotbarSlots[tempIndex];
        highlight.position = slot.GetComponent<RectTransform>().position;
    }

    public void UpdateHotbar()
    {
        for (int i = 0; i < hotbarSlots.Length; i++)
        {
            ItemStack itemStack = inventory.GetHotbarItemAtIndex(i);
            ConsumablesSO consumable = itemStack?.Item.ItemSO as ConsumablesSO;
            if (consumable) hotbarSlots[i].Initialize(consumable.Sprite, consumable.Cooldown, itemStack.Amount);
            else hotbarSlots[i].Initialize(null, 0, 0);
        }

        for (int i = 0; i < skillBarSlots.Length; i++)
        {
            Equipment equipInst = inventory.GetEquipmentAtIndex(4 + i);
            SkillTomeSO skillTome = equipInst?.EquipmentSO as SkillTomeSO;

            if (skillTome) skillBarSlots[i].InitializeSkill(skillTome, skillTome.Element ? skillTome.Element.Icon : null);
            else skillBarSlots[i].InitializeSkill(null, null);
            
        }
    }

    public void UseHotbarItem(int index)
    {
        hotbarSlots[index].IncrementAmount();
        hotbarSlots[index].StartCooldown();
    }

    public void UpdateManaBar(float amount)
    {
        manaBar.fillAmount = amount;
    }

    public void TriggerSkillCooldown(int index)
    {
        skillBarSlots[index].StartCooldown();
    }

    /// <summary>Starts a skill slot's cooldown timer with its real length (for variable cooldowns).</summary>
    public void TriggerSkillCooldown(int index, float seconds)
    {
        if (index < 0 || index >= skillBarSlots.Length) return;
        skillBarSlots[index].StartCooldown(seconds);
    }

    /// <summary>Removes a share of every skill slot's remaining cooldown (Recycle, Defibrillate).</summary>
    public void ReduceSkillCooldowns(float share)
    {
        foreach (SkillSlot slot in skillBarSlots) slot.ReduceCooldown(share);
    }

    /// <summary>The group holding the mana bar together with the health bar (and dash bar): the buff row goes under it.</summary>
    RectTransform ResourceGroup()
    {
        for (Transform t = manaBar.transform.parent; t && !t.GetComponent<Canvas>(); t = t.parent)
            if (t.GetComponentInChildren<HealthBar>(true) && t is RectTransform rect) return rect;
        return manaBar.transform.parent is RectTransform parent && !parent.GetComponent<Canvas>() ? parent : manaBar.rectTransform;
    }
}
