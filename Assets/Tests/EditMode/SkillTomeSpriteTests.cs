using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Every skill tome shows its element's scroll, and changing the element brings the new scroll with it.</summary>
public class SkillTomeSpriteTests
{
    const string ElementRegistryPath = "Assets/ScriptableObjects/Enums/Element/ElementRegistry.asset";

    static IEnumerable<string> Tomes() => AssetDatabase.FindAssets("t:SkillTomeSO", new[] { "Assets/ScriptableObjects" })
        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(path => path);

    [TestCaseSource(nameof(Tomes))]
    public void Tome_ShowsItsElementsScroll(string path)
    {
        var tome = AssetDatabase.LoadAssetAtPath<SkillTomeSO>(path);
        Assert.IsNotNull(tome.Element, $"{tome.name} has no element (run Tools/Decked-Out/Migrate Enums To Assets)");
        Sprite scroll = tome.Element.ScrollSprite;
        if (!scroll) Assert.Ignore($"{tome.Element.name} has no scroll sprite yet");
        Assert.AreEqual(scroll, tome.Sprite, $"{tome.name} ({tome.Element}) shows {(tome.Sprite ? tome.Sprite.name : "nothing")}");
    }

    [Test]
    public void ChangingTheElement_FillsTheMatchingScroll()
    {
        var registry = AssetDatabase.LoadAssetAtPath<ElementRegistrySO>(ElementRegistryPath);
        Assert.IsNotNull(registry, ElementRegistryPath);
        string path = Tomes().First();
        var tome = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SkillTomeSO>(path));
        try
        {
            var data = new SerializedObject(tome);
            foreach (ElementSO element in registry.All.Where(element => element && element.ScrollSprite))
            {
                data.FindProperty("element").objectReferenceValue = element;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsTrue(tome.MatchSpriteToElement(), $"no scroll for {element}");
                Assert.AreEqual(element.ScrollSprite, tome.Sprite);
            }
        }
        finally { Object.DestroyImmediate(tome); }
    }
}
