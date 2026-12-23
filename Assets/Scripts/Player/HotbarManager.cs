using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class HotbarManager : MonoBehaviour
{
    [Tooltip("Refreshes the hotbar and skill bar from the inventory (ScriptableObjects/Events/InventoryUpdated).")]
    [SerializeField] VoidEventChannelSO inventoryUpdated;
    [SerializeField] Player player;
    [SerializeField] UnityEvent<int> onActivateSkill, onUseConsumable;
    [Tooltip("Optional: (slot, seconds). Wire to PlayerUI.TriggerSkillCooldown(int, float) so variable cooldowns show their real length.")]
    [SerializeField] UnityEvent<int, float> onSkillCooldownSet;
    [Tooltip("Optional: share of every remaining cooldown removed. Wire to PlayerUI.ReduceSkillCooldowns.")]
    [SerializeField] UnityEvent<float> onCooldownsReduced;

    int hotbarIndex, cooldownPauses;
    float[] skillCooldowns, hotbarCooldowns;
    int[] skillCharges;
    List<float>[] chargeTimers;

    ConsumablesSO currentConsumable;
    Inventory inventory;
    ConsumablesSO[] hotbar;
    SkillTomeSO[] skillBar;
    SkillManager skillManager;

    void Awake()
    {
        hotbar = new ConsumablesSO[4];
        skillBar = new SkillTomeSO[4];
        hotbarCooldowns = new float[4];
        skillCooldowns = new float[4];
        skillCharges = new int[4];
        chargeTimers = new List<float>[4];
        for (int i = 0; i < 4; i++) chargeTimers[i] = new List<float>();
        inventory = GetComponent<Inventory>();
        skillManager = GetComponent<SkillManager>();
        inventoryUpdated.Subscribe(UpdateHotbar);
        UpdateHotbarIndex(0);
    }

    void OnDestroy()
    {
        if (inventoryUpdated) inventoryUpdated.Unsubscribe(UpdateHotbar);
    }

    void Update()
    {
        bool paused = cooldownPauses > 0;   // Warp: skill cooldowns and charges stop
        for (int i = 0; i < skillCooldowns.Length; i++)
        {
            if (!paused && skillCooldowns[i] > 0) skillCooldowns[i] -= Time.deltaTime;
            if (hotbarCooldowns[i] > 0) hotbarCooldowns[i] -= Time.deltaTime;
            if (!paused) TickCharges(i);
        }
    }

    void TickCharges(int index)
    {
        List<float> timers = chargeTimers[index];
        for (int t = timers.Count - 1; t >= 0; t--)
        {
            timers[t] -= Time.deltaTime;
            if (timers[t] > 0) continue;
            timers.RemoveAt(t);
            skillCharges[index]++;
        }
    }

    /// <summary>Pauses (true) or resumes (false) every skill cooldown and charge recharge. Pauses stack.</summary>
    public void PauseCooldowns(bool paused) => cooldownPauses = Mathf.Max(cooldownPauses + (paused ? 1 : -1), 0);

    /// <summary>Charges ready in a slot (skills with Charges above 1).</summary>
    public int GetCharges(int index) => index >= 0 && index < skillCharges.Length ? skillCharges[index] : 0;

    void Start()
    {
        // Player adds SkillManager in its own Awake if the prefab lacks it, which may run after this Awake.
        if (!skillManager) skillManager = GetComponent<SkillManager>();
    }

    void UpdateHotbar()
    {
        var previous = (SkillTomeSO[])skillBar.Clone();
        for (int i = 0; i < 4; i++)
        {
            Equipment equipInst = inventory.GetEquipmentAtIndex(i + 4);
            SkillTomeSO skillTome = equipInst?.EquipmentSO as SkillTomeSO;
            if (!skillTome)
            {
                if (skillBar[i]) skillBar[i].OnUnequipped(this, i);
                skillBar[i] = null;
            }
            else if (skillBar[i] != skillTome)
            {
                if (skillBar[i]) skillBar[i].OnUnequipped(this, i);
                skillBar[i] = skillTome;
                skillTome.OnEquipped(this, i);
                skillCharges[i] = skillTome.Charges;
                chargeTimers[i].Clear();
            }
        }
        // Skill effects are pooled per tome and only destroyed once the tome is off the hotbar entirely.
        if (!skillManager) skillManager = GetComponent<SkillManager>();
        foreach (SkillTomeSO removed in previous.Distinct())
            if (removed && Array.IndexOf(skillBar, removed) < 0 && skillManager) skillManager.DestroyEffects(removed);
        for (int i = 0; i < 4; i++)
        {
            ItemStack itemStack = inventory.GetHotbarItemAtIndex(i);
            hotbar[i] = itemStack?.Item.ItemSO as ConsumablesSO;
        }
        UpdateHotbarIndex(hotbarIndex);
    }

    public void UpdateHotbarIndex(int index)
    {
        hotbarIndex = Mathf.Clamp(index, 0, 3);
        currentConsumable = hotbar[hotbarIndex];
    }

    /// <summary>
    /// Skill key input. Event-driven skills: press starts (or recasts while casting), release calls OnRelease.
    /// Cost and cooldown are handled by SkillManager; the cooldown starts when the cast ends.
    /// </summary>
    public void ActivateSkill(int index, InputActionPhase inputPhase)
    {
        if (index < 0 || index >= skillBar.Length) return;
        SkillTomeSO skillTomeSO = skillBar[index];
        if (skillTomeSO == null) return;

        HandleEventSkillInput(index, skillTomeSO, inputPhase);
    }

    void HandleEventSkillInput(int index, SkillTomeSO tome, InputActionPhase inputPhase)
    {
        if (!skillManager) return;
        bool castingThis = skillManager.IsCasting && skillManager.ActiveSlot == index;

        switch (inputPhase)
        {
            case InputActionPhase.Started:
                if (castingThis) { tome.OnRecast(skillManager); return; }
                if (skillManager.IsCasting) return;
                if (tome.HandleExtraInput(skillManager, index)) return;
                if (tome.IsInstant)
                {
                    TryCastInstant(index);
                    return;
                }
                if (tome.UsesCharges)
                {
                    if (skillCharges[index] <= 0) return;
                    if (!skillManager.StartSkill(tome, index)) return;
                    skillCharges[index]--;
                    chargeTimers[index].Add(tome.Cooldown);   // each charge recharges on its own
                    onActivateSkill?.Invoke(index);
                    return;
                }
                if (skillCooldowns[index] > 0) return;
                skillManager.StartSkill(tome, index);
                break;
            case InputActionPhase.Canceled:
                if (castingThis) tome.OnRelease(skillManager);
                break;
        }
    }

    /// <summary>
    /// Casts an instant skill in a slot if it's ready (cooldown or charges). Also used by skills that trigger
    /// themselves, like Vanish on dash.
    /// </summary>
    public bool TryCastInstant(int index)
    {
        if (index < 0 || index >= skillBar.Length || !skillBar[index] || !skillManager) return false;
        SkillTomeSO tome = skillBar[index];

        if (tome.UsesCharges)
        {
            if (skillCharges[index] <= 0) return false;
            if (!skillManager.CastInstant(tome, index)) return false;
            skillCharges[index]--;
            chargeTimers[index].Add(tome.Cooldown);
            onActivateSkill?.Invoke(index);
            return true;
        }
        if (skillCooldowns[index] > 0) return false;
        return skillManager.CastInstant(tome, index);
    }

    public Player Player => player;

    /// <summary>Starts a skill slot's cooldown and its UI timer.</summary>
    public void SetSkillCooldown(int index, float seconds)
    {
        if (index < 0 || index >= skillCooldowns.Length) return;
        if (skillBar[index] && skillBar[index].UsesCharges) return;   // charges recharge on their own
        skillCooldowns[index] = Mathf.Max(seconds, 0);
        if (seconds <= 0) return;

        // onSkillCooldownSet carries the real length (variable cooldowns). If nothing listens to it yet,
        // fall back to onActivateSkill, which shows the tome's fixed cooldown.
        if (onSkillCooldownSet != null && onSkillCooldownSet.GetPersistentEventCount() > 0) onSkillCooldownSet.Invoke(index, seconds);
        else onActivateSkill?.Invoke(index);
    }

    /// <summary>Hotbar slot holding this tome, or -1.</summary>
    public int GetSkillSlot(SkillTomeSO tome) => tome ? Array.IndexOf(skillBar, tome) : -1;

    public float GetSkillCooldown(int index) => index >= 0 && index < skillCooldowns.Length ? skillCooldowns[index] : 0;

    /// <summary>Shortens every skill's remaining cooldown by a share (0.5 = halve). Used by Recycle and Defibrillate.</summary>
    public void ReduceCooldowns(float share)
    {
        for (int i = 0; i < skillCooldowns.Length; i++)
        {
            skillCooldowns[i] *= 1 - Mathf.Clamp01(share);
            for (int t = 0; t < chargeTimers[i].Count; t++) chargeTimers[i][t] *= 1 - Mathf.Clamp01(share);
        }
        onCooldownsReduced?.Invoke(Mathf.Clamp01(share));
    }

    public void UseConsumable()
    {
        if (!currentConsumable) return;
        if (hotbarCooldowns[hotbarIndex] > 0) return;
        currentConsumable.ActivateEffect(this);
        inventory.RemoveHotbarItemAtIndex(hotbarIndex, 1);
        hotbarCooldowns[hotbarIndex] = currentConsumable.Cooldown;
        onUseConsumable?.Invoke(hotbarIndex);

        if (inventory.GetHotbarItemAtIndex(hotbarIndex) != null) return;
        hotbar[hotbarIndex] = null;
        currentConsumable = null;
    }

    public void RunCoroutine(IEnumerator coroutine)
    {
        StartCoroutine(coroutine);
    }
}
