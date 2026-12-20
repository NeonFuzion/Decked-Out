using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>Every skill tome shows its element's scroll, and changing the element brings the new scroll with it.</summary>
public class SkillTomeSpriteTests
{
    static IEnumerable<string> Tomes() => AssetDatabase.FindAssets("t:SkillTomeSO", new[] { "Assets/ScriptableObjects" })
        .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p);

    [TestCaseSource(nameof(Tomes))]
    public void Tome_ShowsItsElementsScroll(string path)
    {
        var tome = AssetDatabase.LoadAssetAtPath<SkillTomeSO>(path);
        Sprite scroll = SkillTomeSO.ScrollSprite(tome.Element);
        if (!scroll) Assert.Ignore($"SpellTomes.png has no {SkillTomeSO.ScrollSpriteName(tome.Element)} yet");
        Assert.AreEqual(scroll, tome.Sprite, $"{tome.name} ({tome.Element}) shows {(tome.Sprite ? tome.Sprite.name : "nothing")}");
    }

    [Test]
    public void ChangingTheElement_FillsTheMatchingScroll()
    {
        string path = Tomes().First();
        var tome = Object.Instantiate(AssetDatabase.LoadAssetAtPath<SkillTomeSO>(path));
        try
        {
            var data = new SerializedObject(tome);
            foreach (Element element in new[] { Element.Fire, Element.Ice, Element.Chained, Element.Electric })
            {
                data.FindProperty("element").enumValueIndex = (int)element;
                data.ApplyModifiedPropertiesWithoutUndo();
                Assert.IsTrue(tome.MatchSpriteToElement(), $"no scroll for {element}");
                Assert.AreEqual(SkillTomeSO.ScrollSpriteName(element), tome.Sprite.name);
            }
        }
        finally { Object.DestroyImmediate(tome); }
    }
}
