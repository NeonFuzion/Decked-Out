using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

/// <summary>
/// Checks every skill tome asset and its animation data: clips exist on the player's Animator, animation events use
/// SkillEvents names, every visual field is filled, and the generated effect prefabs are set up correctly.
/// </summary>
public class SkillDataTests
{
    const string PlayerPrefab = "Assets/Prefabs/Player/Player.prefab";
    const string ClipFolder = "Assets/Animations/Player/Skills";
    const string EffectFolder = "Assets/Prefabs/Skills/Effects";

    static IEnumerable<string> TomeNames() => AssetDatabase.FindAssets("t:SkillTomeSO")
        .Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(p => p);

    static SkillTomeSO Load(string path) => AssetDatabase.LoadAssetAtPath<SkillTomeSO>(path);

    static HashSet<string> playerStates;

    static HashSet<string> PlayerStates()
    {
        if (playerStates != null) return playerStates;
        playerStates = new HashSet<string>();
        var player = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefab);
        var controller = player.GetComponentsInChildren<Animator>(true)
            .Select(a => a.runtimeAnimatorController as AnimatorController).FirstOrDefault(c => c);
        if (!controller) return playerStates;
        foreach (AnimatorControllerLayer layer in controller.layers) Collect(layer.stateMachine, playerStates);
        return playerStates;
    }

    static void Collect(AnimatorStateMachine machine, HashSet<string> names)
    {
        foreach (ChildAnimatorState s in machine.states) names.Add(s.state.name);
        foreach (ChildAnimatorStateMachine m in machine.stateMachines) Collect(m.stateMachine, names);
    }

    [Test]
    public void ThereAreSkills() => Assert.Greater(TomeNames().Count(), 0);

    [TestCaseSource(nameof(TomeNames))]
    public void FirstClip_IsAStateOnThePlayer(string path)
    {
        SkillTomeSO tome = Load(path);
        if (tome.IsInstant) Assert.Pass("instant skill, no clip");
        Assert.IsFalse(string.IsNullOrEmpty(tome.FirstClip), "First Clip is empty");
        CollectionAssert.Contains(PlayerStates(), tome.FirstClip, $"Player.controller has no state {tome.FirstClip}");
    }

    [TestCaseSource(nameof(TomeNames))]
    public void EveryEffectField_IsFilled(string path)
    {
        var so = new SerializedObject(Load(path));
        var missing = new List<string>();
        SerializedProperty p = so.GetIterator();
        while (p.NextVisible(true))
        {
            if (p.propertyType != SerializedPropertyType.ObjectReference || p.objectReferenceValue) continue;
            if (p.type != "PPtr<$GameObject>") continue;
            missing.Add(p.propertyPath);
        }
        Assert.IsEmpty(missing, "empty prefab fields: " + string.Join(", ", missing));
    }

    [TestCaseSource(nameof(TomeNames))]
    public void CostAndCooldown_AreNotNegative(string path)
    {
        SkillTomeSO tome = Load(path);
        Assert.GreaterOrEqual(tome.ResourceCost, 0);
        Assert.GreaterOrEqual(tome.Cooldown, 0);
    }

    [Test]
    public void SkillClips_OnlySendKnownEvents()
    {
        var known = new HashSet<string>(typeof(SkillEvents)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Where(f => f.IsLiteral && f.FieldType == typeof(string))
            .Select(f => (string)f.GetRawConstantValue()));
        var bad = new List<string>();
        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip", new[] { ClipFolder }))
        {
            var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(AssetDatabase.GUIDToAssetPath(guid));
            foreach (AnimationEvent e in AnimationUtility.GetAnimationEvents(clip))
                if (e.functionName == "OnSkillAnimEvent" && !known.Contains(e.stringParameter)) bad.Add($"{clip.name}: {e.stringParameter}");
        }
        Assert.IsEmpty(bad, "unknown events: " + string.Join(", ", bad));
    }

    static IEnumerable<string> EffectPrefabs() => AssetDatabase.FindAssets("t:Prefab", new[] { EffectFolder })
        .Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(p => p);

    [TestCaseSource(nameof(EffectPrefabs))]
    public void EffectPrefab_IsASkillObjectWithoutAnimator(string path)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Assert.IsNotNull(prefab.GetComponent<SkillObject>(), "SkillObject");
        Assert.IsNotNull(prefab.GetComponent<SkillVisual>(), "SkillVisual");
        // An Animator would make PlayOrRun wait for clip events that effect prefabs don't have.
        Assert.IsNull(prefab.GetComponentInChildren<Animator>(), "Animator");
    }
}
