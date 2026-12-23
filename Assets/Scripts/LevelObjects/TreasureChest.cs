using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;

public class TreasureChest : RoomObject
{
    [Tooltip("An unspawned chest appears when the room's fight ends (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [SerializeField] UnityEvent onOpen, onSpawn;

    TreasureChestData treasureChestData;

    public UnityEvent OnOpen { get => onOpen; }

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {

    }

    void OnDestroy()
    {
        if (combatState) combatState.UnsubscribeEnded(SpawnChest);
    }

    void OpenChest()
    {
        onOpen?.Invoke();
        gameObject.SetActive(false);
    }

    void SpawnChest()
    {
        treasureChestData.CurrentTreasureChestState = TreasureChestData.TreasureChestState.Spawned;
        gameObject.SetActive(true);
        onSpawn?.Invoke();
    }

    public void OnClick()
    {
        if (treasureChestData.CurrentTreasureChestState != TreasureChestData.TreasureChestState.Spawned) return;
        treasureChestData.CurrentTreasureChestState = TreasureChestData.TreasureChestState.Opened;
        GetComponent<Animator>().CrossFade("OpenChest", 0, 0);
    }

    public override RoomObjectData Initialize(DungeonGenerator dungeonGenerator)
    {
        if (dungeonGenerator is null) throw new System.ArgumentNullException(nameof(dungeonGenerator));
        return new TreasureChestData(false, new(), new(), dungeonGenerator.LootPool.ToList());
    }

    public override void LoadData(RoomObjectData roomObjectData, DungeonGenerator dungeonGenerator)
    {
        treasureChestData = roomObjectData as TreasureChestData;

        LootDrops script = GetComponent<LootDrops>();
        script.CommonDrops = treasureChestData.CommonDrops;
        script.RareDrops = treasureChestData.RareDrops;
        script.SingleDrops = treasureChestData.SingleDrops;

        if (treasureChestData.CurrentTreasureChestState == TreasureChestData.TreasureChestState.None)
            treasureChestData.CurrentTreasureChestState = TreasureChestData.TreasureChestState.Unspawned;

        switch (treasureChestData.CurrentTreasureChestState)
        {
            case TreasureChestData.TreasureChestState.Unspawned:
                combatState.SubscribeEnded(SpawnChest);
                gameObject.SetActive(false);
                break;
            case TreasureChestData.TreasureChestState.Opened:
                gameObject.SetActive(false);
                break;
        }
    }
}

public class TreasureChestData : RoomObjectData
{
    public TreasureChestState CurrentTreasureChestState;
    public List<ItemSO> CommonDrops, RareDrops, SingleDrops;

    public TreasureChestData(bool isActive, List<ItemSO> commonDrops, List<ItemSO> rareDrops, List<ItemSO> singleDrops) : base(isActive)
    {
        CurrentTreasureChestState = TreasureChestState.Unspawned;

        CommonDrops = commonDrops;
        RareDrops = rareDrops;
        SingleDrops = singleDrops;
    }

    public enum TreasureChestState { None, Unspawned, Spawned, Opened }
}