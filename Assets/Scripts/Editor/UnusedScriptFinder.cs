using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Finds scripts that nothing uses: no other script names their types, and no prefab, scene or asset
/// holds them as a component or ScriptableObject. Writes Logs/UnusedScripts.txt.
/// "Delete Legacy Scripts" moves the listed legacy files to the OS trash (git still has them too).
/// </summary>
public static class UnusedScriptFinder
{
    const string ReportPath = "Logs/UnusedScripts.txt";

    static readonly Regex TypeDecl = new Regex(@"\b(?:class|struct|enum|interface)\s+(\w+)");

    // Drop a file named Logs/RunUnusedScripts.txt (content "report" or "delete") to run a menu item on the next reload.
    const string TriggerPath = "Logs/RunUnusedScripts.txt";

    static double nextPoll;

    [InitializeOnLoadMethod]
    static void Hook() => EditorApplication.update += Poll;

    static void Poll()
    {
        if (EditorApplication.timeSinceStartup < nextPoll) return;
        nextPoll = EditorApplication.timeSinceStartup + 2;
        if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
        RunFromTrigger();
    }

    static void RunFromTrigger()
    {
        if (!File.Exists(TriggerPath)) return;
        string cmd = File.ReadAllText(TriggerPath).Trim();
        File.Delete(TriggerPath);
        EditorApplication.delayCall += () =>
        {
            if (cmd == "delete") DeleteLegacy();
            else if (cmd.StartsWith("refs")) ReportRefs(cmd.Split('\n').Skip(1).Select(l => l.Trim()).Where(l => l.Length > 0));
            else Report();
        };
    }

    static void ReportRefs(IEnumerable<string> paths)
    {
        var texts = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && new[] { ".prefab", ".unity", ".asset", ".controller" }.Contains(Path.GetExtension(p)))
            .ToDictionary(p => p, p => { try { return File.ReadAllText(p); } catch { return ""; } });
        var sb = new StringBuilder();
        foreach (string path in paths)
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            sb.AppendLine(path);
            foreach (var kv in texts.Where(kv => kv.Key != path && kv.Value.Contains(guid))) sb.AppendLine("    used by: " + kv.Key);
        }
        File.WriteAllText("Logs/Refs.txt", sb.ToString());
        Debug.Log("Wrote Logs/Refs.txt");
    }

    [MenuItem("Tools/Decked-Out/Report Unused Scripts")]
    public static void Report()
    {
        string[] scriptPaths = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets/Scripts" })
            .Select(AssetDatabase.GUIDToAssetPath)
            .Where(p => p.EndsWith(".cs") && !p.Contains("/Editor/"))
            .ToArray();
        Dictionary<string, string> source = AssetDatabase.FindAssets("t:MonoScript", new[] { "Assets" })
            .Select(AssetDatabase.GUIDToAssetPath).Where(p => p.EndsWith(".cs")).Distinct()
            .ToDictionary(p => p, File.ReadAllText);

        // Every text-serialized asset that can hold a script reference.
        string[] exts = { ".prefab", ".unity", ".asset", ".controller", ".overrideController", ".mat", ".playable" };
        var assetText = new Dictionary<string, string>();
        foreach (string p in AssetDatabase.GetAllAssetPaths())
        {
            if (!p.StartsWith("Assets/") || !exts.Contains(Path.GetExtension(p))) continue;
            try { assetText[p] = File.ReadAllText(p); } catch { }
        }

        var sb = new StringBuilder();
        foreach (string path in scriptPaths.OrderBy(p => p))
        {
            string guid = AssetDatabase.AssetPathToGUID(path);
            string[] types = TypeDecl.Matches(source[path]).Cast<Match>().Select(m => m.Groups[1].Value).Distinct().ToArray();
            var codeRefs = source.Where(kv => kv.Key != path && types.Any(t => Regex.IsMatch(kv.Value, $@"\b{t}\b")))
                                 .Select(kv => Path.GetFileName(kv.Key)).ToList();
            var assetRefs = assetText.Where(kv => kv.Value.Contains(guid)).Select(kv => kv.Key).ToList();
            sb.AppendLine($"{path}\tcode={codeRefs.Count}\tassets={assetRefs.Count}");
            foreach (string c in codeRefs.Take(8)) sb.AppendLine($"    code: {c}");
            foreach (string a in assetRefs.Take(12)) sb.AppendLine($"    asset: {a}");
            if (assetRefs.Count > 12) sb.AppendLine($"    asset: ... +{assetRefs.Count - 12} more");
        }
        Directory.CreateDirectory("Logs");
        File.WriteAllText(ReportPath, sb.ToString());
        Debug.Log($"Report Unused Scripts: wrote {ReportPath} ({scriptPaths.Length} scripts, {assetText.Count} assets scanned).");
    }

    // From the report: the old SkillObject skill system (replaced by event-driven tomes) and dead stubs.
    static readonly string[] Legacy =
    {
        // Weapons merged into Character (Knight); weapon items removed.
        "Assets/Scripts/Weapons/WeaponSO.cs",
        "Assets/Scripts/Weapons/SwordSO.cs",
        "Assets/Scripts/Weapons/MagicWeaponSO.cs",
        "Assets/ScriptableObjects/Items/Weapons",
        // Replaced by SkillObject's lifetime and repeat timers.
        "Assets/Scripts/Universal/Timer.cs",
        "Assets/Scripts/Universal/MultiTrigger.cs",
    };

    // Prefabs that held a deleted component: their missing-script entries are removed before the delete.
    static readonly string[] CleanAfterDelete = { "Assets/Sprites/Effects/IceWall.prefab" };

    [MenuItem("Tools/Decked-Out/Delete Legacy Scripts")]
    public static void DeleteLegacy()
    {
        string[] existing = Legacy.Where(p => File.Exists(p) || Directory.Exists(p)).ToArray();
        if (existing.Length == 0) { Debug.Log("Delete Legacy Scripts: nothing to delete."); return; }

        // Prefabs that held a now-empty script: drop the missing components first.
        foreach (string prefabPath in CleanAfterDelete)
        {
            if (!File.Exists(prefabPath)) continue;
            GameObject root = PrefabUtility.LoadPrefabContents(prefabPath);
            int removed = root.GetComponentsInChildren<Transform>(true).Sum(t => GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject));
            if (removed > 0) PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
            PrefabUtility.UnloadPrefabContents(root);
            Debug.Log($"Delete Legacy Scripts: removed {removed} missing component(s) from {prefabPath}.");
        }

        // Safety: keep anything a scene, prefab or asset outside this list still points at.
        string[] exts = { ".prefab", ".unity", ".asset", ".controller", ".overrideController" };
        var others = AssetDatabase.GetAllAssetPaths()
            .Where(p => p.StartsWith("Assets/") && exts.Contains(Path.GetExtension(p)) && !Legacy.Any(l => p == l || p.StartsWith(l + "/")))
            .ToDictionary(p => p, p => { try { return File.ReadAllText(p); } catch { return ""; } });
        var kept = new StringBuilder();
        existing = existing.Where(p =>
        {
            string guid = AssetDatabase.AssetPathToGUID(p);
            var users = others.Where(kv => kv.Value.Contains(guid)).Select(kv => kv.Key).ToList();
            if (users.Count > 0) kept.AppendLine($"{p}\n    used by: {string.Join("\n    used by: ", users)}");
            return users.Count == 0;
        }).ToArray();
        if (kept.Length > 0)
        {
            File.WriteAllText("Logs/LegacyKept.txt", kept.ToString());
            Debug.LogWarning("Delete Legacy Scripts: some items are still referenced and were kept; see Logs/LegacyKept.txt");
        }
        var failed = new List<string>();
        bool ok = AssetDatabase.MoveAssetsToTrash(existing, failed);
        AssetDatabase.Refresh();
        Debug.Log($"Delete Legacy Scripts: moved {existing.Length - failed.Count} items to the trash." +
                  (failed.Count > 0 ? " Failed: " + string.Join(", ", failed) : ""));
    }
}
