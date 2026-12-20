using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Tools > Decked-Out > Add Sorting Layers (also runs on every editor load): makes sure the sorting layers
/// Default, Effects, UI exist in that order (see SortingLayers). Existing layers are left alone.
/// </summary>
[InitializeOnLoad]
static class SortingLayerSetup
{
    static SortingLayerSetup() => EditorApplication.delayCall += Ensure;

    [MenuItem("Tools/Decked-Out/Add Sorting Layers")]
    static void Ensure()
    {
        Object tagManager = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset").FirstOrDefault();
        if (!tagManager) return;
        var so = new SerializedObject(tagManager);
        SerializedProperty layers = so.FindProperty("m_SortingLayers");
        if (layers == null) return;

        bool changed = false;
        foreach (string name in new[] { SortingLayers.Effects, SortingLayers.UI })
        {
            bool found = false;
            for (int i = 0; i < layers.arraySize && !found; i++)
                found = layers.GetArrayElementAtIndex(i).FindPropertyRelative("name").stringValue == name;
            if (found) continue;

            int index = layers.arraySize;
            layers.InsertArrayElementAtIndex(index);
            SerializedProperty layer = layers.GetArrayElementAtIndex(index);
            layer.FindPropertyRelative("name").stringValue = name;
            layer.FindPropertyRelative("uniqueID").uintValue = UniqueId(name, layers);
            layer.FindPropertyRelative("locked").boolValue = false;
            changed = true;
        }
        if (!changed) return;
        so.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssets();
        Debug.Log("Add Sorting Layers: sorting layers are now " + string.Join(", ", SortingLayer.layers.Select(l => l.name)));
    }

    /// <summary>A stable, non-zero id not used by another sorting layer.</summary>
    static uint UniqueId(string name, SerializedProperty layers)
    {
        uint id = 2166136261;
        foreach (char c in name) id = (id ^ c) * 16777619;
        while (true)
        {
            if (id == 0) id = 1;
            bool taken = false;
            for (int i = 0; i < layers.arraySize; i++)
                if (layers.GetArrayElementAtIndex(i).FindPropertyRelative("uniqueID").uintValue == id) taken = true;
            if (!taken) return id;
            id++;
        }
    }
}
