using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// The sorting layers above Default (added by Tools > Decked-Out > Add Sorting Layers, which runs on editor load):
/// - Effects: every skill visual (SkillObject moves its renderers here), so effects draw over enemies and the player.
/// - UI: world-space and camera canvases (health bars, damage numbers, the HUD), so they stay on top of effects.
/// If a layer is missing, nothing is moved and everything stays on Default as before.
/// </summary>
public static class SortingLayers
{
    public const string Effects = "Effects";
    public const string UI = "UI";

    public static bool Exists(string layerName)
    {
        foreach (SortingLayer layer in SortingLayer.layers)
            if (layer.name == layerName) return true;
        return false;
    }

    /// <summary>Puts every renderer under root (particles, sprites, lines, trails) on the Effects layer.</summary>
    public static void MoveToEffects(GameObject root)
    {
        if (root is null) throw new System.ArgumentNullException(nameof(root));
        if (!Exists(Effects)) return;
        int id = SortingLayer.NameToID(Effects);
        foreach (Renderer renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.sortingLayerID = id;
    }

    /// <summary>Moves the scene's world-space and camera canvases that are still on Default to the UI layer.</summary>
    public static void RaiseCanvases()
    {
        if (!Exists(UI)) return;
        int id = SortingLayer.NameToID(UI);
        foreach (Canvas canvas in Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
        {
            if (!canvas.isRootCanvas || canvas.renderMode == RenderMode.ScreenSpaceOverlay) continue;
            if (canvas.sortingLayerID == 0) canvas.sortingLayerID = id;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        RaiseCanvases();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => RaiseCanvases();
}
