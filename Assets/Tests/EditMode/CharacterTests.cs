using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>The Knight prefab and the base stat table.</summary>
public class CharacterTests
{
    const string KnightPath = "Assets/Prefabs/Characters/Knight.prefab";
    const string StatRegistryPath = "Assets/ScriptableObjects/Enums/Stat/StatRegistry.asset";

    static StatRegistrySO Registry()
    {
        var registry = AssetDatabase.LoadAssetAtPath<StatRegistrySO>(StatRegistryPath);
        Assert.IsNotNull(registry, StatRegistryPath);
        return registry;
    }

    [Test]
    public void StatRegistry_ListsEveryStatOnce()
    {
        StatRegistrySO registry = Registry();
        Assert.IsTrue(registry.All.All(stat => stat), "the registry has an empty entry");
        Assert.AreEqual(registry.All.Count, registry.All.Distinct().Count(), "a stat is listed twice");
        string[] statPaths = AssetDatabase.FindAssets("t:StatSO").Select(AssetDatabase.GUIDToAssetPath).ToArray();
        Assert.AreEqual(statPaths.Length, registry.All.Count, "every StatSO asset should be in the registry");
    }

    [Test]
    public void StatRegistry_NamedSlotsAreFilled()
    {
        StatRegistrySO registry = Registry();
        StatSO[] slots = { registry.Attack, registry.Magic, registry.Defense, registry.Health, registry.Mana,
            registry.ManaRegen, registry.DisruptionAffinity, registry.StaggerMultiplier, registry.DefensePenetration,
            registry.MoveSpeed, registry.AttackSpeed, registry.DamageBonus, registry.PhysicalProtection,
            registry.MagicProtection, registry.SummonDamageBonus };
        Assert.IsTrue(slots.All(slot => slot && registry.All.Contains(slot)), "a named slot is empty or not in the list");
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
        StatRegistrySO registry = Registry();
        var stats = knight.BuildStats(registry);
        Assert.Greater(stats[registry.Health], 0);
        Assert.AreEqual(registry.All.Count, stats.Count);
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
