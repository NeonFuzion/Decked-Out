using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu]
public class DungeonRoomLayout : ScriptableObject
{
    [SerializeField] Sprite roomIcon;
    [Tooltip("Show this room's icon on the map from the start, before the player has been there. " +
             "Rooms with a Boss Spawner are always shown.")]
    [SerializeField] bool revealOnMap;
    [SerializeField] List<TileInfo> floorTiles, wallTiles, northExitTiles, eastExitTiles, southExitTiles, westExitTiles;
    [SerializeField] List<Vector2> roomTransitionPositions;
    [SerializeField] List<PrefabPositionPair> roomObjectPositions;

    public Sprite RoomIcon { get => roomIcon; set => roomIcon = value; }
    /// <summary>True if the map shows this room before it's explored (set by hand, or any room with a boss spawner).</summary>
    public bool RevealOnMap => revealOnMap || (roomObjectPositions != null &&
        roomObjectPositions.Exists(pair => pair.Prefab && pair.Prefab.GetComponent<BossSpawner>()));
    public List<TileInfo> FloorTiles { get => floorTiles; set => floorTiles = value; }
    public List<TileInfo> WallTiles { get => wallTiles; set => wallTiles = value; }
    public List<TileInfo> NorthExitTiles { get => northExitTiles; set => northExitTiles = value; }
    public List<TileInfo> EastExitTiles { get => eastExitTiles; set => eastExitTiles = value; }
    public List<TileInfo> SouthExitTiles { get => southExitTiles; set => southExitTiles = value; }
    public List<TileInfo> WestExitTiles { get => westExitTiles; set => westExitTiles = value; }
    public List<Vector2> RoomTransitionPositions { get => roomTransitionPositions; set => roomTransitionPositions = value; }
    public List<PrefabPositionPair> RoomObjectPositions { get => roomObjectPositions; set => roomObjectPositions = value; }
}
