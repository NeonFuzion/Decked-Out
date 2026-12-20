using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Build Test Arena
/// Makes Scenes/TestArena.unity: a copy of DungeonScene2 (same player, UI, managers and starting room) plus a
/// TestArena object that lists every skill tome and enemy prefab. Rerunning it refreshes those lists in place.
/// The PlayMode tests load this scene.
/// </summary>
public static class TestArenaBuilder
{
    public const string ScenePath = "Assets/Scenes/TestArena.unity";
    const string SourceScene = "Assets/Scenes/DungeonScene2.unity";
    const string TriggerPath = "Logs/BuildTestArena.txt";
    /// <summary>Prototype enemies from early testing, kept out of the arena.</summary>
    static readonly string[] EarlyTestEnemies = { "Skeleton", "CubeMachine" };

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
        EditorApplication.delayCall += () => Build(false);
    }

    [MenuItem("Tools/Decked-Out/Build Test Arena")]
    public static void BuildFromMenu() => Build(true);

    static void Build(bool askToSave)
    {
        if (askToSave && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (!askToSave) EditorSceneManager.SaveOpenScenes();

        if (!File.Exists(ScenePath))
        {
            if (!AssetDatabase.CopyAsset(SourceScene, ScenePath))
            {
                Debug.LogError($"Build Test Arena: couldn't copy {SourceScene}.");
                return;
            }
        }

        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        TestArena arena = Object.FindAnyObjectByType<TestArena>();
        if (!arena) arena = new GameObject("TestArena").AddComponent<TestArena>();

        var so = new SerializedObject(arena);
        Fill(so.FindProperty("skillTomes"), AssetDatabase.FindAssets("t:SkillTomeSO")
            .Select(g => AssetDatabase.LoadAssetAtPath<SkillTomeSO>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(t => t).OrderBy(t => t.name).Cast<Object>().ToArray());
        Fill(so.FindProperty("enemyPrefabs"), AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Enemies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p && p.GetComponent<Enemy>() && !EarlyTestEnemies.Contains(p.name)).OrderBy(p => p.name).Cast<Object>().ToArray());
        so.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log($"Build Test Arena: {ScenePath} ready with {arena.SkillTomes.Count} skills and {arena.EnemyPrefabs.Count} enemies. Press Play, F1 toggles the panel.");
    }

    static void Fill(SerializedProperty list, Object[] items)
    {
        if (list is null) throw new System.ArgumentNullException(nameof(list));
        if (items is null) throw new System.ArgumentNullException(nameof(items));
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++) list.GetArrayElementAtIndex(i).objectReferenceValue = items[i];
    }
}
