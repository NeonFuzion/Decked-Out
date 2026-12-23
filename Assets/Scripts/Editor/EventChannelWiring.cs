using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Wire Event Channels. Fills every empty event-channel field in prefabs and scenes with
/// the channel asset of the same name from ScriptableObjects/Events (field "roomChanged" → RoomChanged.asset),
/// in the scenes in use (Build Settings + test arena, see ProjectScenes), then deletes the emptied EventManager.cs. Run it once after the EventManager → channels change, and again
/// whenever a new channel field is added. Fields it can't fill are listed in Logs/EventChannelWiring.txt.
/// Running it again only fills what is still empty.
/// </summary>
static class EventChannelWiring
{
    const string ChannelFolder = "Assets/ScriptableObjects/Events";
    const string OldEventManagerPath = "Assets/Scripts/Static/EventManager.cs";
    const string ReportPath = "Logs/EventChannelWiring.txt";

    [MenuItem("Tools/Decked-Out/Wire Event Channels")]
    static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        Dictionary<string, string> channels = LoadChannels();
        var report = new StringBuilder("Event channel wiring\n\n");
        int filled = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int before = filled;
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    // Parts of nested prefabs and variants get their channels from their own prefab asset.
                    if (component && !PrefabUtility.IsPartOfPrefabInstance(component))
                        filled += FillChannels(component, path, channels, report);
                if (filled != before) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        // Only the scenes in use (Build Settings + test arena); the user's open scenes come back afterwards.
        ProjectScenes.ForEachSceneInUse((scene, path) =>
        {
            int before = filled;
            foreach (MonoBehaviour component in Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (component && !PrefabUtility.IsPartOfPrefabInstance(component))
                    filled += FillChannels(component, path, channels, report);
            return filled != before;
        });
        if (File.Exists(OldEventManagerPath) && AssetDatabase.DeleteAsset(OldEventManagerPath))
            report.AppendLine($"\nDeleted {OldEventManagerPath}");

        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log($"EventChannelWiring: filled {filled} fields. Report in {ReportPath}.\n{report}");
    }

    /// <summary>
    /// Every channel asset's path in the folder, by field name (asset name with a lower-case first letter). Paths,
    /// not the assets: opening a scene unloads assets nothing holds, so they are loaded again where they're used.
    /// </summary>
    static Dictionary<string, string> LoadChannels()
    {
        return AssetDatabase.FindAssets("t:ScriptableObject", new[] { ChannelFolder })
            .Select(AssetDatabase.GUIDToAssetPath)
            .ToDictionary(path => { string name = Path.GetFileNameWithoutExtension(path); return char.ToLowerInvariant(name[0]) + name.Substring(1); });
    }

    /// <summary>Fills this component's empty channel fields. Returns how many it filled.</summary>
    static int FillChannels(MonoBehaviour component, string path, Dictionary<string, string> channels, StringBuilder report)
    {
        var serialized = new SerializedObject(component);
        SerializedProperty property = serialized.GetIterator();
        int filled = 0;
        bool enterChildren = true;
        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;   // top-level fields only
            if (property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue) continue;
            if (!IsChannelField(property)) continue;
            ScriptableObject channel = channels.TryGetValue(property.name, out string channelPath)
                ? AssetDatabase.LoadAssetAtPath<ScriptableObject>(channelPath) : null;
            if (!channel)
            {
                report.AppendLine($"  ! {path} ({component.gameObject.name}): no asset for {component.GetType().Name}.{property.name}");
                continue;
            }
            property.objectReferenceValue = channel;
            if (!property.objectReferenceValue)   // wrong channel type for the field
            {
                report.AppendLine($"  ! {path} ({component.gameObject.name}): {channel.name} doesn't fit {component.GetType().Name}.{property.name}");
                continue;
            }
            report.AppendLine($"  {path} ({component.gameObject.name}): {component.GetType().Name}.{property.name} = {channel.name}");
            filled++;
        }
        if (filled > 0)
        {
            serialized.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(component);
        }
        return filled;
    }

    /// <summary>True for fields typed as one of the channel classes (their type names end in EventChannelSO, or CombatStateSO).</summary>
    static bool IsChannelField(SerializedProperty property)
    {
        string type = property.type;   // "PPtr<$VoidEventChannelSO>"
        return type.Contains("EventChannelSO") || type.Contains("CombatStateSO");
    }
}
