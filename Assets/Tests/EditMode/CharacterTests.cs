using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>The Knight prefab and the base stat table.</summary>
public class CharacterTests
{
    const string KnightPath = "Assets/Prefabs/Characters/Knight.prefab";

    [Test]
    public void DefaultStats_CoverEveryStat()
    {
        var stats = Character.DefaultStats();
        foreach (PlayerStat stat in Enum.GetValues(typeof(PlayerStat)))
            if (stat != PlayerStat.None) Assert.IsTrue(stats.ContainsKey(stat), $"DefaultStats has no {stat}");
    }

    [Test]
    public void Knight_PrefabIsAKnight()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath);
        Assert.IsNotNull(prefab, KnightPath);
        Assert.IsInstanceOf<Knight>(prefab.GetComponent<Character>());
    }

    [Test]
    public void Knight_HasAWeapon()
    {
        var knight = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath).GetComponent<Knight>();
        Assert.IsNotNull(knight.WeaponSprite, "weapon sprite");
        Assert.Greater(knight.ComboLength, 0, "attack combo");
        Assert.IsTrue(knight.AttackCombo.All(step => !string.IsNullOrEmpty(step.Animation)), "every combo step names an animation");
    }

    [Test]
    public void Knight_StatsBuildFromDefaults()
    {
        var knight = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath).GetComponent<Knight>();
        var stats = knight.BuildStats();
        Assert.Greater(stats[PlayerStat.Health], 0);
        Assert.AreEqual(Character.DefaultStats().Count, stats.Count);
    }

    [Test]
    public void ComboIndex_WrapsAround()
    {
        var knight = AssetDatabase.LoadAssetAtPath<GameObject>(KnightPath).GetComponent<Knight>();
        int index = 0;
        for (int i = 0; i < knight.ComboLength; i++) index = knight.NextComboIndex(index);
        Assert.AreEqual(0, index);
    }
}
