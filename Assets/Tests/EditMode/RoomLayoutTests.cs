using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Every dungeon room layout: four transitions, four exits whose corridors are floor, spawners, chests and stations
/// standing on floor (trees may sit on the wall edge), and every combat layout registered in DungeonScene2.
/// </summary>
public class RoomLayoutTests
{
    const string LayoutFolder = "Assets/ScriptableObjects/DungeonRoomLayouts";

    static IEnumerable<string> Layouts() => AssetDatabase.FindAssets("t:DungeonRoomLayout", new[] { LayoutFolder })
        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);

    static DungeonRoomLayout Load(string path) => AssetDatabase.LoadAssetAtPath<DungeonRoomLayout>(path);

    static HashSet<Vector3Int> Cells(List<TileInfo> tiles) => new (tiles.Select(t => t.Position));

    [TestCaseSource(nameof(Layouts))]
    public void HasFourTransitions(string path) => Assert.AreEqual(4, Load(path).RoomTransitionPositions.Count, "N, E, S, W");

    [TestCaseSource(nameof(Layouts))]
    public void EveryExitIsAFloorCorridor(string path)
    {
        DungeonRoomLayout layout = Load(path);
        HashSet<Vector3Int> floor = Cells(layout.FloorTiles);
        var exits = new Dictionary<string, List<TileInfo>>
        {
            { "North", layout.NorthExitTiles }, { "East", layout.EastExitTiles },
            { "South", layout.SouthExitTiles }, { "West", layout.WestExitTiles },
        };
        foreach (var exit in exits)
        {
            Assert.IsNotEmpty(exit.Value, $"{exit.Key} exit has no tiles");
            Assert.IsTrue(exit.Value.All(t => floor.Contains(t.Position)), $"{exit.Key} exit has cells with no floor under them");
        }
    }

    [TestCaseSource(nameof(Layouts))]
    public void Interactables_StandOnFloor_NotInWalls(string path)
    {
        DungeonRoomLayout layout = Load(path);
        HashSet<Vector3Int> floor = Cells(layout.FloorTiles), walls = Cells(layout.WallTiles);
        var bad = new List<string>();
        foreach (PrefabPositionPair pair in layout.RoomObjectPositions)
        {
            Assert.IsNotNull(pair.Prefab, "a room object has no prefab");
            Assert.IsNotNull(pair.Prefab.GetComponent<RoomObject>(), $"{pair.Prefab.name} has no RoomObject");
            if (pair.Prefab.GetComponent<BreakableRoomObject>()) continue;   // trees may stand on the wall edge as decoration
            var cell = new Vector3Int(Mathf.FloorToInt(pair.Position.x), Mathf.FloorToInt(pair.Position.y), 0);
            if (!floor.Contains(cell) || walls.Contains(cell)) bad.Add($"{pair.Prefab.name} at {pair.Position}");
        }
        Assert.IsEmpty(bad, "off the floor: " + string.Join(", ", bad));
    }

    [TestCaseSource(nameof(Layouts))]
    public void TransitionsAreOnFloor(string path)
    {
        DungeonRoomLayout layout = Load(path);
        HashSet<Vector3Int> floor = Cells(layout.FloorTiles);
        foreach (Vector2 t in layout.RoomTransitionPositions)
        {
            var cell = new Vector3Int(Mathf.FloorToInt(t.x), Mathf.FloorToInt(t.y), 0);
            var below = cell + Vector3Int.down;   // a transition can sit on a cell edge
            Assert.IsTrue(floor.Contains(cell) || floor.Contains(below), $"transition at {t} isn't on the floor");
        }
    }

    [Test]
    public void EveryCombatLayout_IsInTheDungeon()
    {
        var scene = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/Scenes/DungeonScene2.unity");
        Assert.IsNotNull(scene);
        string yaml = System.IO.File.ReadAllText("Assets/Scenes/DungeonScene2.unity");
        var missing = AssetDatabase.FindAssets("t:DungeonRoomLayout", new[] { LayoutFolder + "/CombatRooms" })
            .Where(g => !yaml.Contains(g)).Select(g => System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g))).ToList();
        Assert.IsEmpty(missing, "not in DungeonScene2's DungeonGenerator: " + string.Join(", ", missing) + " (Tools > Decked-Out > Register Room Layouts)");
        int layoutsAt = yaml.IndexOf("\n  layouts:", System.StringComparison.Ordinal);
        Assert.Greater(layoutsAt, 0, "no DungeonGenerator layouts list in DungeonScene2");
        string list = yaml.Substring(layoutsAt, yaml.IndexOf("\n  specialLayouts:", layoutsAt, System.StringComparison.Ordinal) - layoutsAt);
        Assert.IsFalse(list.Contains("{fileID: 0}"), "DungeonScene2's layouts list has empty slots");
    }

    [Test]
    public void BossRoom_HasABossSpawner_WithABoss()
    {
        DungeonRoomLayout layout = Load(LayoutFolder + "/SpecialRooms/BossRoom.asset");
        Assert.IsNotNull(layout, "no BossRoom layout");
        BossSpawner spawner = layout.RoomObjectPositions.Select(p => p.Prefab ? p.Prefab.GetComponent<BossSpawner>() : null).FirstOrDefault(s => s);
        Assert.IsNotNull(spawner, "the boss room has no BossSpawner");
        Assert.IsNotNull(spawner.BossPrefab, "the BossSpawner has no boss prefab");
        Enemy boss = spawner.BossPrefab.GetComponent<Enemy>();
        Assert.IsNotNull(boss, $"{spawner.BossPrefab.name} has no Enemy");
        Assert.IsTrue(boss.IsBoss, $"{spawner.BossPrefab.name} isn't marked Is Boss");
    }
}
