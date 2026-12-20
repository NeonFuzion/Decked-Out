using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Register Room Layouts
/// Puts every layout in DungeonRoomLayouts/CombatRooms into the Layouts list of the DungeonGenerator in the dungeon
/// scenes (DungeonScene2 and TestArena), so new combat rooms join the random pool. Existing entries are kept.
/// </summary>
public static class RoomLayoutRegistrar
{
    const string CombatFolder = "Assets/ScriptableObjects/DungeonRoomLayouts/CombatRooms";
    static readonly string[] Scenes = { "Assets/Scenes/DungeonScene2.unity", "Assets/Scenes/TestArena.unity" };
    const string TriggerPath = "Logs/RegisterRoomLayouts.txt";

    static double nextPoll;

    [InitializeOnLoadMethod]
    static void Hook() => EditorApplication.update += Poll;

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 1;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if (!File.Exists(TriggerPath)) return;
        File.Delete(TriggerPath);
        EditorApplication.delayCall += () => Register(false);
    }

    [MenuItem("Tools/Decked-Out/Register Room Layouts")]
    public static void RegisterFromMenu() => Register(true);

    static void Register(bool askToSave)
    {
        if (askToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!askToSave) EditorSceneManager.SaveOpenScenes();
        AssetDatabase.Refresh();
        string returnTo = EditorSceneManager.GetActiveScene().path;

        foreach (string scenePath in Scenes)
        {
            if (!File.Exists(scenePath)) continue;
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            // Load after opening: opening a scene unloads assets loaded before it, which would save as empty references.
            DungeonRoomLayout[] combat = AssetDatabase.FindAssets("t:DungeonRoomLayout", new[] { CombatFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<DungeonRoomLayout>(AssetDatabase.GUIDToAssetPath(g)))
                .Where(l => l).OrderBy(l => l.name).ToArray();
            int added = 0;
            foreach (DungeonGenerator generator in Object.FindObjectsByType<DungeonGenerator>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(generator);
                SerializedProperty list = so.FindProperty("layouts");
                // Keep the existing layouts (dropping empty slots), then append any combat layout not yet listed.
                var current = Enumerable.Range(0, list.arraySize).Select(i => list.GetArrayElementAtIndex(i).objectReferenceValue)
                    .Where(o => o).Distinct().ToList();
                int before = list.arraySize;
                foreach (DungeonRoomLayout layout in combat)
                {
                    if (current.Contains(layout)) continue;
                    current.Add(layout);
                    added++;
                }
                list.arraySize = current.Count;
                for (int i = 0; i < current.Count; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = current[i];
                if (before != current.Count) added = Mathf.Max(added, 1);
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            if (added > 0)
            {
                EditorSceneManager.MarkSceneDirty(scene);
                EditorSceneManager.SaveScene(scene);
            }
            Debug.Log($"Register Room Layouts: {scenePath}: added {added}, {combat.Length} combat layouts in total.");
        }

        if (!string.IsNullOrEmpty(returnTo)) EditorSceneManager.OpenScene(returnTo, OpenSceneMode.Single);
    }
}
