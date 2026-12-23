using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Tools > Decked-Out > Migrate Enums To Assets. One-time migration for the PlayerStat/Element enums becoming
/// StatSO/ElementSO assets, and for the singletons replaced by references. Run it once, right after the new code
/// compiles and before saving any tome, armor, consumable, debuff or character prefab (saving one first drops its
/// old enum number). Steps:
/// 1. Text pass: in every .asset, .prefab and .unity file, fields that held an enum number (and prefab-instance
///    overrides of them) are rewritten to point at the matching asset, by the enums' old order (the registries keep
///    that order). Stat 0 (None) becomes empty.
/// 2. Reference pass: fills the new reference fields that are still empty (stat registry, status bar channel,
///    enemy attack elements, Bleed/Burned elements, and in scenes the Inventory and debuff icon pool).
/// 3. Deletes the emptied Element.cs.
/// 4. Renames the Electric element and its effect prefabs to Lightning (GUIDs kept, so references hold).
/// A report goes to the Console and to Logs/EnumMigration.txt. Running it again only does what is still left.
/// </summary>
static class EnumMigration
{
    const string StatRegistryPath = "Assets/ScriptableObjects/Enums/Stat/StatRegistry.asset";
    const string ElementRegistryPath = "Assets/ScriptableObjects/Enums/Element/ElementRegistry.asset";
    const string StatusBarChannelPath = "Assets/ScriptableObjects/Events/StatusBarChannel.asset";
    const string OldElementScriptPath = "Assets/Scripts/Universal/Element.cs";
    const string ReportPath = "Logs/EnumMigration.txt";

    /// <summary>Assets renamed from Electric to Lightning: path now, new name (no extension).</summary>
    static readonly (string path, string newName)[] Renames =
    {
        ("Assets/ScriptableObjects/Enums/Element/Electric.asset", "Lightning"),
        ("Assets/Prefabs/Skills/Effects/CastElectric.prefab", "CastLightning"),
        ("Assets/Prefabs/Skills/Effects/ChargeElectric.prefab", "ChargeLightning"),
        ("Assets/Prefabs/Skills/Effects/HitElectric.prefab", "HitLightning"),
    };

    /// <summary>Fields that stored an enum number: the class that declares them, the field name, and which enum.</summary>
    static readonly (Type owner, string field, bool isStat)[] EnumFields =
    {
        (typeof(SkillTomeSO), "element", false),
        (typeof(SkillTomeSO), "spriteElement", false),
        (typeof(Character), "element", false),
        (typeof(Character), "stat", true),           // baseStats[].stat
        (typeof(PoisonedDebuff), "element", false),
        (typeof(ArmorSO), "stat", true),             // substats[].stat
        (typeof(StatBuffConsumableSO), "playerStat", true),
    };

    /// <summary>Attack elements for each enemy, by the element asset's name. Base-class field first.</summary>
    static readonly (Type enemy, string field, string element)[] EnemyElements =
    {
        (typeof(Slime), "attackElement", "Water"),
        (typeof(Bird), "attackElement", "Wind"),
        (typeof(FlowerSpirit), "attackElement", "Nature"),
        (typeof(CubeMachine), "attackElement", "Fire"),
        (typeof(RockySlime), "attackElement", "Nature"),
        (typeof(RockySlime), "earthProjectileElement", "Earth"),
        (typeof(RockySlime), "natureProjectileElement", "Nature"),
        (typeof(TreeSpirit), "attackElement", "Physical"),
        (typeof(TreeSpirit), "projectileElement", "Nature"),
        (typeof(SlimeDryad), "attackElement", "Physical"),
        (typeof(SlimeDryad), "leechElement", "Nature"),
    };

    static readonly Regex ScriptLine = new (@"^\s*m_Script: \{fileID: 11500000, guid: ([0-9a-f]{32})");
    static readonly Regex FieldLine = new (@"^(\s*(?:- )?)(\w+): (-?\d+)\s*$");
    static readonly Regex TargetLine = new (@"^\s*- target: \{fileID: (-?\d+), guid: ([0-9a-f]{32})");
    static readonly Regex PropertyPathLine = new (@"^\s*propertyPath: (.+?)\s*$");
    static readonly Regex ValueLine = new (@"^(\s*)value: (-?\d+)\s*$");
    static readonly Regex ObjectReferenceLine = new (@"^(\s*)objectReference: .*$");

    [MenuItem("Tools/Decked-Out/Migrate Enums To Assets")]
    static void Run()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();

        var statRegistry = AssetDatabase.LoadAssetAtPath<StatRegistrySO>(StatRegistryPath);
        var elementRegistry = AssetDatabase.LoadAssetAtPath<ElementRegistrySO>(ElementRegistryPath);
        var channel = AssetDatabase.LoadAssetAtPath<StatusBarChannelSO>(StatusBarChannelPath);
        if (!statRegistry || !elementRegistry || !channel)
        {
            Debug.LogError($"EnumMigration: missing {StatRegistryPath}, {ElementRegistryPath} or {StatusBarChannelPath}. Nothing changed.");
            return;
        }

        var report = new StringBuilder("Enum migration\n\n== Text pass (enum numbers → assets)\n");
        var context = new MigrationContext(statRegistry, elementRegistry, channel, report);

        try
        {
            AssetDatabase.StartAssetEditing();
            try { RewriteEnumNumbers(context); }
            finally { AssetDatabase.StopAssetEditing(); }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            report.Append("\n== Reference pass (new fields)\n");
            FillAssetReferences(context);
            FillPrefabReferences(context);
            FillSceneReferences(context);
            AssetDatabase.SaveAssets();

            report.Append("\n== Renames (Electric → Lightning)\n");
            RenameAssets(context);

            if (File.Exists(OldElementScriptPath) && AssetDatabase.DeleteAsset(OldElementScriptPath))
                report.Append($"\nDeleted {OldElementScriptPath}\n");
        }
        finally
        {
            if (originalSetup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
        }

        Directory.CreateDirectory(Path.GetDirectoryName(ReportPath));
        File.WriteAllText(ReportPath, report.ToString());
        Debug.Log($"EnumMigration done: {context.ChangeCount} changes. Full report in {ReportPath}.\n{report}");
    }

    /// <summary>What the passes share: the registries, the lookups built from them and the report.</summary>
    sealed class MigrationContext
    {
        // Loaded on every use: opening a scene unloads assets nothing holds, which would leave stored ones destroyed.
        public StatRegistrySO StatRegistry => AssetDatabase.LoadAssetAtPath<StatRegistrySO>(StatRegistryPath);
        public ElementRegistrySO ElementRegistry => AssetDatabase.LoadAssetAtPath<ElementRegistrySO>(ElementRegistryPath);
        public StatusBarChannelSO Channel => AssetDatabase.LoadAssetAtPath<StatusBarChannelSO>(StatusBarChannelPath);
        public readonly StringBuilder Report;
        public int ChangeCount;
        /// <summary>Script GUID → (field name → is a stat) for every class that has one of the enum fields.</summary>
        public readonly Dictionary<string, Dictionary<string, bool>> FieldsByScript = new ();
        readonly Dictionary<string, Type> typesByPrefabObject = new ();

        public MigrationContext(StatRegistrySO statRegistry, ElementRegistrySO elementRegistry, StatusBarChannelSO channel, StringBuilder report)
        {
            Report = report;
            foreach (string guid in AssetDatabase.FindAssets("t:MonoScript"))
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guid));
                Type type = script ? script.GetClass() : null;
                if (type == null) continue;
                Dictionary<string, bool> fields = FieldsOf(type);
                if (fields.Count > 0) FieldsByScript[guid] = fields;
            }
        }

        public static Dictionary<string, bool> FieldsOf(Type type)
        {
            Dictionary<string, bool> fields = new ();
            foreach (var (owner, field, isStat) in EnumFields)
                if (owner.IsAssignableFrom(type)) fields[field] = isStat;
            return fields;
        }

        public ElementSO Element(string assetName) => ElementRegistry.All.FirstOrDefault(element => element && element.name == assetName);

        /// <summary>The YAML reference for an old enum number, or null if the number is out of range.</summary>
        public string ReferenceFor(int number, bool isStat)
        {
            if (isStat && number == 0) return "{fileID: 0}";   // PlayerStat.None
            int index = isStat ? number - 1 : number;
            IReadOnlyList<ScriptableObject> list = isStat ? (IReadOnlyList<ScriptableObject>)StatRegistry.All : ElementRegistry.All;
            if (index < 0 || index >= list.Count || !list[index]) return null;
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(list[index]));
            return $"{{fileID: 11400000, guid: {guid}, type: 2}}";
        }

        /// <summary>Type of the object a prefab-instance override targets, or null if it can't be found.</summary>
        public Type TargetType(string prefabGuid, long localId)
        {
            string key = prefabGuid + ":" + localId;
            if (typesByPrefabObject.TryGetValue(key, out Type cached)) return cached;
            Type found = null;
            string path = AssetDatabase.GUIDToAssetPath(prefabGuid);
            if (!string.IsNullOrEmpty(path))
                foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(path))
                    if (asset && AssetDatabase.TryGetGUIDAndLocalFileIdentifier(asset, out string _, out long id) && id == localId)
                    {
                        found = asset.GetType();
                        break;
                    }
            typesByPrefabObject[key] = found;
            return found;
        }

        public void Log(string line)
        {
            Report.AppendLine(line);
            ChangeCount++;
        }
    }

    // ------------------------------------------------------------------ 1. Text pass

    static void RewriteEnumNumbers(MigrationContext context)
    {
        IEnumerable<string> files = Directory.EnumerateFiles("Assets", "*.*", SearchOption.AllDirectories)
            .Where(path => path.EndsWith(".asset") || path.EndsWith(".prefab") || path.EndsWith(".unity"));
        foreach (string path in files)
        {
            string text = File.ReadAllText(path);
            if (!text.StartsWith("%YAML")) continue;   // binary file
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";
            string[] lines = text.Split(new[] { newline }, StringSplitOptions.None);
            int changed = RewriteLines(lines, path, context);
            if (changed == 0) continue;
            File.WriteAllText(path, string.Join(newline, lines));
        }
    }

    /// <summary>Rewrites one file's lines in place. Returns how many fields changed.</summary>
    static int RewriteLines(string[] lines, string path, MigrationContext context)
    {
        int changed = 0;
        Dictionary<string, bool> fields = null;   // enum fields of the current MonoBehaviour document
        string targetGuid = null;                 // current prefab-instance override target
        long targetId = 0;
        bool? overrideIsStat = null;              // the current override's propertyPath is an enum field

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (line.StartsWith("--- !u!")) { fields = null; targetGuid = null; overrideIsStat = null; continue; }

            Match match = ScriptLine.Match(line);
            if (match.Success) { context.FieldsByScript.TryGetValue(match.Groups[1].Value, out fields); continue; }

            match = TargetLine.Match(line);
            if (match.Success) { targetId = long.Parse(match.Groups[1].Value); targetGuid = match.Groups[2].Value; overrideIsStat = null; continue; }

            match = PropertyPathLine.Match(line);
            if (match.Success && targetGuid != null) { overrideIsStat = OverrideKind(match.Groups[1].Value, targetGuid, targetId, context); continue; }

            if (overrideIsStat.HasValue)
            {
                match = ValueLine.Match(line);
                if (match.Success && i + 1 < lines.Length && ObjectReferenceLine.IsMatch(lines[i + 1]))
                {
                    string reference = context.ReferenceFor(int.Parse(match.Groups[2].Value), overrideIsStat.Value);
                    if (reference == null) { context.Report.AppendLine($"  ! {path}: override value {match.Groups[2].Value} is out of range, left as is"); continue; }
                    lines[i] = match.Groups[1].Value + "value: ";
                    lines[i + 1] = ObjectReferenceLine.Match(lines[i + 1]).Groups[1].Value + "objectReference: " + reference;
                    context.Log($"  {path}: override {match.Groups[2].Value} → {reference}");
                    overrideIsStat = null;
                    changed++;
                    i++;
                    continue;
                }
            }

            if (fields == null) continue;
            match = FieldLine.Match(line);
            if (!match.Success || !fields.TryGetValue(match.Groups[2].Value, out bool isStat)) continue;
            string replacement = context.ReferenceFor(int.Parse(match.Groups[3].Value), isStat);
            if (replacement == null) { context.Report.AppendLine($"  ! {path}: {match.Groups[2].Value} = {match.Groups[3].Value} is out of range, left as is"); continue; }
            lines[i] = $"{match.Groups[1].Value}{match.Groups[2].Value}: {replacement}";
            context.Log($"  {path}: {match.Groups[2].Value} {match.Groups[3].Value} → {replacement}");
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// For an override's propertyPath (e.g. "baseStats.Array.data[2].stat"): true if it is a stat field, false if
    /// an element field, null if neither, judged by the field's last name and the overridden object's type.
    /// </summary>
    static bool? OverrideKind(string propertyPath, string targetGuid, long targetId, MigrationContext context)
    {
        string field = propertyPath.Substring(propertyPath.LastIndexOf('.') + 1);
        if (!EnumFields.Any(entry => entry.field == field)) return null;
        Type type = context.TargetType(targetGuid, targetId);
        if (type == null) return null;
        return MigrationContext.FieldsOf(type).TryGetValue(field, out bool isStat) ? isStat : (bool?)null;
    }

    // ------------------------------------------------------------------ 2. Reference pass

    static void FillAssetReferences(MigrationContext context)
    {
        FillOnAssets<BleedDebuff>("damageElement", context.Element("Physical"), context);
        FillOnAssets<BurnedDebuff>("damageElement", context.Element("Fire"), context);
    }

    static void FillOnAssets<T>(string field, Object value, MigrationContext context) where T : Object
    {
        foreach (string guid in AssetDatabase.FindAssets("t:" + typeof(T).Name))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset && Fill(asset, field, value)) context.Log($"  {path}: {field} = {value.name}");
        }
    }

    static void FillPrefabReferences(MigrationContext context)
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int before = context.ChangeCount;
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    // Parts of nested prefabs and variants get their values from their own prefab asset.
                    if (!component || PrefabUtility.IsPartOfPrefabInstance(component)) continue;
                    FillAssetFields(component, path, context);
                }
                if (context.ChangeCount != before) PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
    }

    /// <summary>References to assets, which prefabs and scenes alike can hold.</summary>
    static void FillAssetFields(MonoBehaviour component, string path, MigrationContext context)
    {
        string where = $"{path} ({component.gameObject.name})";
        if (component is Player && Fill(component, "statRegistry", context.StatRegistry))
            context.Log($"  {where}: Player.statRegistry");
        if (component is Enemy && !((Enemy)component).IsBoss && Fill(component, "statusBarChannel", context.Channel))
            context.Log($"  {where}: {component.GetType().Name}.statusBarChannel");
        if (component is StatusBarObjectPool && Fill(component, "channel", context.Channel))
            context.Log($"  {where}: StatusBarObjectPool.channel");
        foreach (var (enemy, field, elementName) in EnemyElements)
            if (enemy == component.GetType() && Fill(component, field, context.Element(elementName)))
                context.Log($"  {where}: {enemy.Name}.{field} = {elementName}");
    }

    /// <summary>Only the scenes in use (Build Settings + test arena, see ProjectScenes); unused scenes are left alone.</summary>
    static void FillSceneReferences(MigrationContext context)
    {
        foreach (string path in ProjectScenes.ScenesInUse())
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int before = context.ChangeCount;
            MonoBehaviour[] components = Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Inventory inventory = components.OfType<Inventory>().FirstOrDefault();
            DebuffIconObjectPool iconPool = components.OfType<DebuffIconObjectPool>().FirstOrDefault();

            foreach (MonoBehaviour component in components)
            {
                if (!component) continue;
                if (!PrefabUtility.IsPartOfPrefabInstance(component)) FillAssetFields(component, path, context);
                // Scene objects can only be referenced from the scene, so these are set even on prefab instances.
                string where = $"{path} ({component.gameObject.name})";
                if (inventory && (component is PlayerUI || component is CraftingMenu) && Fill(component, "inventory", inventory))
                    context.Log($"  {where}: {component.GetType().Name}.inventory");
                if (iconPool && component is StatusBarObjectPool && Fill(component, "iconPool", iconPool))
                    context.Log($"  {where}: StatusBarObjectPool.iconPool");
            }
            if (context.ChangeCount != before) EditorSceneManager.SaveScene(scene);
        }
    }

    // ------------------------------------------------------------------ 4. Renames

    static void RenameAssets(MigrationContext context)
    {
        foreach (var (path, newName) in Renames)
        {
            if (!File.Exists(path)) continue;   // already renamed
            string error = AssetDatabase.RenameAsset(path, newName);
            if (string.IsNullOrEmpty(error)) context.Log($"  {path} → {newName}");
            else context.Report.AppendLine($"  ! {path}: {error}");
        }
    }

    /// <summary>Sets an empty object-reference field. Returns true if it was empty and is now set.</summary>
    static bool Fill(Object target, string field, Object value)
    {
        if (!value) return false;
        var serialized = new SerializedObject(target);
        SerializedProperty property = serialized.FindProperty(field);
        if (property == null || property.propertyType != SerializedPropertyType.ObjectReference || property.objectReferenceValue) return false;
        property.objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(target);
        return true;
    }
}
