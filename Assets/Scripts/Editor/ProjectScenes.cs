using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// The scenes editor tools should touch: the enabled scenes in Build Settings plus the test arena. Unused scenes
/// (disabled in Build Settings, like the old DungeonScene) are left alone. ForEachSceneInUse opens each one in turn
/// and always puts the scenes the user had open back afterwards, even if a step throws.
/// </summary>
static class ProjectScenes
{
    /// <summary>Paths of the scenes in use: enabled Build Settings scenes, then the test arena if it exists.</summary>
    public static IReadOnlyList<string> ScenesInUse()
    {
        List<string> paths = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToList();
        if (File.Exists(TestArenaBuilder.ScenePath) && !paths.Contains(TestArenaBuilder.ScenePath)) paths.Add(TestArenaBuilder.ScenePath);
        return paths.Where(File.Exists).ToList();
    }

    /// <summary>
    /// Opens each scene in use and calls <paramref name="visit"/> with it and its path; saves the scene when visit
    /// returns true. Asks to save the user's modified scenes first and returns false if they cancel.
    /// </summary>
    public static bool ForEachSceneInUse(Func<Scene, string, bool> visit)
    {
        if (visit is null) throw new ArgumentNullException(nameof(visit));
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

        SceneSetup[] originalSetup = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            foreach (string path in ScenesInUse())
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                if (visit(scene, path)) EditorSceneManager.SaveScene(scene);
            }
        }
        finally
        {
            if (originalSetup.Length > 0) EditorSceneManager.RestoreSceneManagerSetup(originalSetup);
        }
        return true;
    }
}
