using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

public class DungeonGenerator : MonoBehaviour
{
    [Tooltip("Raised on fast travel (ScriptableObjects/Events/RoomChanged).")]
    [SerializeField] VoidEventChannelSO roomChanged;
    [Tooltip("Started when an unsafe room loads, ended when it's cleared (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [Tooltip("Map clicks asking to move the player to a room (ScriptableObjects/Events/FastTravelRequested).")]
    [SerializeField] Vector2EventChannelSO fastTravelRequested;
    [Tooltip("Raised with the room's position after a fast travel succeeds (ScriptableObjects/Events/FastTravelled).")]
    [SerializeField] Vector2EventChannelSO fastTravelled;
    [SerializeField] int roomLength;
    [SerializeField] float chestSpawnChance, specialRoomChance;
    [Tooltip("Rooms after the first are randomly mirrored left-right and/or up-down, so each layout shows up in up to four orientations.")]
    [SerializeField] bool mirrorRooms = true;
    [SerializeField] Tilemap wallTilemap, floorTilemap;
    [SerializeField] GameObject player, roomObjectParent, dungeonCreator;
    [SerializeField] GameObject[] enemies;
    [SerializeField] ItemSO[] lootPool;
    [SerializeField] RoomTransition[] roomTransitions;
    [SerializeField] DungeonRoomLayout[] layouts, specialLayouts, singleSpawnLayouts;
    [SerializeField] UnityEvent onRoomCleared;
    [SerializeField] UnityEvent<DungeonRoom[]> onCreateRooms;
    [SerializeField] UnityEvent<Direction> onRoomChanged;

    int enemyQuota, currentEnemyQuota;

    List<DungeonRoom> roomList;
    DungeonRoom currentRoom;

    public bool IsRoomCleared { get => currentRoom.IsSafe; set => currentRoom.IsSafe = value; }

    public ItemSO[] LootPool { get => lootPool; }
    public GameObject[] EnemyPool { get => enemies; }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        dungeonCreator.SetActive(false);
        DungeonRoom oldRoom = new (new (), new(), specialLayouts[0], this);
        roomList = new() { oldRoom };

        GeneratePath(oldRoom, Vector2.zero, 0, roomLength);

        // Before the map and the first room load, and with fresh room-object data for the new layout
        // (the old layout's chests and spawners would otherwise be loaded into the boss room).
        foreach (DungeonRoomLayout roomLayout in singleSpawnLayouts)
        {
            roomList[Random.Range(1, roomList.Count)].SetLayout(roomLayout, this);
        }

        while (roomObjectParent.transform.childCount > 0)
        {
            DestroyImmediate(roomObjectParent.transform.GetChild(0).gameObject);
        }

        onCreateRooms?.Invoke(roomList.ToArray());

        currentRoom = roomList[0];
        LoadRoom(Direction.None);
    }

    // Update is called once per frame
    void Update()
    {

    }

    Direction VectorToDirection(Vector2 vector)
    {
        Direction direction = Direction.North;
        if (vector == Vector2.up) direction = Direction.North;
        else if (vector == Vector2.right) direction = Direction.East;
        else if (vector == Vector2.down) direction = Direction.South;
        else if (vector == Vector2.left) direction = Direction.West;
        else if (vector == Vector2.zero) direction = Direction.None;
        return direction;
    }

    public static Vector2 DirectionToVector(Direction direction)
    {
        Vector2 vector = Vector2.zero;
        switch ((int)direction)
        {
            case 0: vector = Vector2.up; break;
            case 1: vector = Vector2.right; break;
            case 2: vector = Vector2.down; break;
            case 3: vector = Vector2.left; break;
            case 4: vector = Vector2.zero; break;
        }
        return vector;
    }

    void PlaceTiles(List<TileInfo> tiles, Tilemap tilemap, DungeonRoom room)
    {
        if (tiles is null) throw new System.ArgumentNullException(nameof(tiles));
        if (tilemap is null) throw new System.ArgumentNullException(nameof(tilemap));
        tilemap.SetTiles(tiles.Select(t => room.Flip(t.Position)).ToArray(), tiles.Select(t => t.Tile).ToArray());
    }

    void GeneratePath(DungeonRoom oldRoom, Vector2 lastDirection, int currentPathLength, int pathLength)
    {
        if (oldRoom is null) throw new System.ArgumentNullException(nameof(oldRoom));
        List<Vector2> availableDirections = new() { Vector2.up, Vector2.right, Vector2.down, Vector2.left };
        if (availableDirections.Contains(-lastDirection)) availableDirections.Remove(-lastDirection);
        Vector2 direction = availableDirections[Random.Range(0, 3)];

        DungeonRoom newRoom;
        Vector2 newPostion = oldRoom.Position + direction;
        Direction newExit = VectorToDirection(-direction);
        DungeonRoom exitingRoom = FindRoomAtPosition(newPostion);
        if (exitingRoom != null)
        {
            exitingRoom.AddExit(newExit);
            newRoom = exitingRoom;
        }
        else
        {
            float roomRandom = Random.Range(0, 100);
            DungeonRoomLayout layout = roomRandom < specialRoomChance ? specialLayouts[Random.Range(1, specialLayouts.Length)] : layouts[Random.Range(0, layouts.Length)];
            newRoom = new (newPostion, new() { newExit }, layout, this);
            if (mirrorRooms)
            {
                newRoom.FlipX = Random.value < 0.5f;
                newRoom.FlipY = Random.value < 0.5f;
            }
            roomList.Add(newRoom);
        }
        oldRoom.AddExit(VectorToDirection(direction));

        if (currentPathLength >= pathLength) return;
        for (int i = 0; i < Random.Range(1, 3); i++)
            GeneratePath(newRoom, direction, currentPathLength + 1, pathLength);
    }

    public DungeonRoom FindRoomAtPosition(Vector2 position)
    {
        return roomList.FirstOrDefault(room => room.Position == position);
    }

    /// <summary>The room the player is in.</summary>
    public DungeonRoom CurrentRoom => currentRoom;

    /// <summary>
    /// Map fast-travel: moves the player straight to a cleared room (the player arrives at its south side).
    /// Refused during a fight, or for a room that isn't cleared. Returns whether the player moved; on success
    /// Fast Travelled is raised with the room's position. Reached from the map through Fast Travel Requested.
    /// </summary>
    public bool TeleportTo(Vector2 position)
    {
        DungeonRoom target = FindRoomAtPosition(position);
        if (target == null || target == currentRoom || !target.IsSafe) return false;
        if (combatState.InCombat || (currentRoom != null && !currentRoom.IsSafe)) return false;
        roomChanged.Raise();
        LoadRoom(target, Direction.None);
        if (fastTravelled) fastTravelled.Raise(position);
        return true;
    }

    void OnEnable()
    {
        if (fastTravelRequested) fastTravelRequested.Subscribe(TeleportOnRequest);
    }

    void OnDisable()
    {
        if (fastTravelRequested) fastTravelRequested.Unsubscribe(TeleportOnRequest);
    }

    /// <summary>Fast Travel Requested listener. A refused request (combat, uncleared room) is simply ignored.</summary>
    void TeleportOnRequest(Vector2 position) => TeleportTo(position);

    public void LoadRoom(Direction direction)
    {
        if (currentRoom == null) return;
        LoadRoom(FindRoomAtPosition(currentRoom.Position + DirectionToVector(direction)), direction);
    }

    void LoadRoom(DungeonRoom room, Direction direction)
    {
        if (room == null) return;
        SkillObject.ReleaseLeftBehind();   // zones, summons and projectiles stay with the room they were cast in
        currentRoom = room;
        onRoomChanged?.Invoke(direction);
        currentEnemyQuota = 0;
        enemyQuota = 0;
        List<Direction> exits = currentRoom.Exits;
        DungeonRoomLayout roomLayout = currentRoom.DungeonRoomLayout;

        // Transitions and exits are in world directions; a mirrored room takes them from the opposite side of its layout.
        List<Vector2> transitionPositions = roomLayout.RoomTransitionPositions;
        RoomTransition transition;
        for (int i = 0; i < transitionPositions.Count && i < roomTransitions.Length; i++)
        {
            transition = roomTransitions[i];
            transition.transform.position = currentRoom.Flip(transitionPositions[(int)currentRoom.LayoutDirection((Direction)i)]);
            transition.ResetBarrier();
        }

        wallTilemap.ClearAllTiles();
        floorTilemap.ClearAllTiles();
        PlaceTiles(roomLayout.FloorTiles, floorTilemap, currentRoom);

        List<TileInfo> wallTiles = new(roomLayout.WallTiles);
        for (int i = 0; i < 4; i++)
        {
            var world = (Direction)i;
            if (!exits.Contains(world)) wallTiles.AddRange(ExitTiles(roomLayout, currentRoom.LayoutDirection(world)));
        }
        PlaceTiles(wallTiles, wallTilemap, currentRoom);

        switch (direction)
        {
            case Direction.North: roomTransitions[2].GetComponent<RoomTransition>().SpawnPlayer(player); break;
            case Direction.East: roomTransitions[3].GetComponent<RoomTransition>().SpawnPlayer(player); break;
            case Direction.South: roomTransitions[0].GetComponent<RoomTransition>().SpawnPlayer(player); break;
            case Direction.West: roomTransitions[1].GetComponent<RoomTransition>().SpawnPlayer(player); break;
            case Direction.None: roomTransitions[2].GetComponent<RoomTransition>().SpawnPlayer(player); break;
        }
        
        for (int i = 0; i < 4; i++)
        {
            bool containsExit = exits.Contains((Direction)i);
            roomTransitions[i].gameObject.SetActive(containsExit);
        }

        for (int i = roomObjectParent.transform.childCount - 1; i >= 0; i--)
        {
            GameObject roomObject = roomObjectParent.transform.GetChild(i).gameObject;
            Destroy(roomObject);
        }

        List<PrefabPositionPair> dataPairs = currentRoom.DungeonRoomLayout.RoomObjectPositions;
        for (int i = 0; i < dataPairs.Count; i++)
        {
            GameObject roomObject = Instantiate(dataPairs[i].Prefab, roomObjectParent.transform);
            roomObject.transform.position = currentRoom.Flip(dataPairs[i].Position);
            RoomObject script = roomObject.GetComponent<RoomObject>();
            script.LoadData(currentRoom.RoomObjects[i], this);
        }

        foreach (RoomTransition roomTransition in roomTransitions)
        {
            if (currentRoom.IsSafe) roomTransition.ResetBarrier();
            else roomTransition.LockBarrier();
        }

        if (currentRoom.IsSafe) return;
        combatState.StartCombat();
    }

    static List<TileInfo> ExitTiles(DungeonRoomLayout layout, Direction direction) => direction switch
    {
        Direction.North => layout.NorthExitTiles,
        Direction.East => layout.EastExitTiles,
        Direction.South => layout.SouthExitTiles,
        _ => layout.WestExitTiles,
    };

    public void IncrementCurrentEnemyQuota()
    {
        currentEnemyQuota++;

        if (currentEnemyQuota < enemyQuota) return;
        currentRoom.IsSafe = true;
        onRoomCleared?.Invoke();
        combatState.EndCombat();
    }

    public void IncrementEnemyQuota()
    {
        enemyQuota++;
    }
}

[System.Serializable]
public enum Direction { North, East, South, West, None }

public class DungeonRoom
{
    bool isSafe;

    List<Direction> exits;
    List<RoomObjectData> roomObjects;
    Vector2 position;
    DungeonRoomLayout layout;

    public bool IsSafe { get => isSafe; set => isSafe = value; }

    public Vector2 Position { get => position; }
    public List<Direction> Exits { get => exits; }
    public List<RoomObjectData> RoomObjects { get => roomObjects; }

    public DungeonRoomLayout DungeonRoomLayout => layout;

    /// <summary>Gives the room a different layout, with new room-object data to match.</summary>
    public void SetLayout(DungeonRoomLayout layout, DungeonGenerator dungeonGenerator)
    {
        if (layout is null) throw new System.ArgumentNullException(nameof(layout));
        this.layout = layout;
        roomObjects = layout.RoomObjectPositions.Select(x => x.Prefab.GetComponent<RoomObject>().Initialize(dungeonGenerator)).ToList();
    }

    /// <summary>Mirror this room's layout left-right (swaps its East and West sides).</summary>
    public bool FlipX { get; set; }
    /// <summary>Mirror this room's layout up-down (swaps its North and South sides).</summary>
    public bool FlipY { get; set; }

    /// <summary>A layout tile cell as placed in this room (cell x covers x..x+1, so it mirrors to -x-1).</summary>
    public Vector3Int Flip(Vector3Int cell) => new (FlipX ? -cell.x - 1 : cell.x, FlipY ? -cell.y - 1 : cell.y, cell.z);

    /// <summary>A layout position as placed in this room.</summary>
    public Vector2 Flip(Vector2 position) => new (FlipX ? -position.x : position.x, FlipY ? -position.y : position.y);

    /// <summary>Which side of the layout faces the given world direction in this room.</summary>
    public Direction LayoutDirection(Direction world)
    {
        if (FlipX && world == Direction.East) return Direction.West;
        if (FlipX && world == Direction.West) return Direction.East;
        if (FlipY && world == Direction.North) return Direction.South;
        if (FlipY && world == Direction.South) return Direction.North;
        return world;
    }

    public DungeonRoom(Vector2 position, List<Direction> exits, DungeonRoomLayout layout, DungeonGenerator dungeonGenerator)
    {
        if (layout is null) throw new System.ArgumentNullException(nameof(layout));
        this.position = position;
        this.exits = exits;
        this.layout = layout;

        isSafe = true;

        roomObjects = layout.RoomObjectPositions.Select(x => x.Prefab.GetComponent<RoomObject>().Initialize(dungeonGenerator)).ToList();
    }

    public void AddExit(Direction direction)
    {
        if (exits.Contains(direction)) return;
        exits.Add(direction);
    }
}

[System.Serializable]
public struct PrefabPositionPair
{
    [SerializeField] GameObject prefab;
    [SerializeField] Vector2 position;

    public GameObject Prefab { get => prefab; }
    public Vector2 Position { get => position; }

    public PrefabPositionPair(GameObject prefab, Vector2 position)
    {
        this.prefab = prefab;
        this.position = position;
    }
}