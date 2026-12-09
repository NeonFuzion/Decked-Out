using NUnit.Framework;
using UnityEngine;

/// <summary>Damage, defense, shields and death on Health.</summary>
public class HealthTests
{
    GameObject go;
    Health health;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("Health Test");
        health = go.AddComponent<Health>();
        // The script's default references spawn damage numbers and hit sparks, which need the game's UI.
        var so = new UnityEditor.SerializedObject(health);
        so.FindProperty("prefabDmgObj").objectReferenceValue = null;
        so.FindProperty("prefabHitEffect").objectReferenceValue = null;
        so.ApplyModifiedPropertiesWithoutUndo();
        health.Initialize(100, 0);
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    int Hit(int amount, float penetration = 0) => health.TakeDamage(amount, Element.Physical, Vector2.zero, penetration);

    [Test]
    public void NoDefense_TakesFullDamage()
    {
        Assert.AreEqual(10, Hit(10));
        Assert.AreEqual(90, health.HP);
    }

    [Test]
    public void Defense_ReducesDamage()
    {
        health.SetDefense(50);   // 10 x 50 / (50 + 50)
        Assert.AreEqual(5, Hit(10));
    }

    [Test]
    public void DefensePenetration_IgnoresDefense()
    {
        health.SetDefense(50);
        Assert.AreEqual(10, Hit(10, 1));
    }

    [Test]
    public void DefenseModifier_AddsToDefense_AndNeverGoesNegative()
    {
        health.SetDefense(10);
        health.AddDefenseModifier(40);
        Assert.AreEqual(50, health.EffectiveDefense);
        health.AddDefenseModifier(-1000);
        Assert.AreEqual(0, health.EffectiveDefense);
    }

    [Test]
    public void Shield_AbsorbsBeforeHealth()
    {
        health.AddShield(15);
        Hit(10);
        Assert.AreEqual(100, health.HP);
        Assert.AreEqual(5, health.Shield);
        Hit(10);
        Assert.AreEqual(95, health.HP);
        Assert.AreEqual(0, health.Shield);
    }

    [Test]
    public void Invincible_TakesNoDamage()
    {
        health.SetInvincibility(true);
        Assert.AreEqual(0, Hit(50));
        Assert.AreEqual(100, health.HP);
    }

    [Test]
    public void Death_FiresOnce_AndLaterHitsAreIgnored()
    {
        int deaths = 0;
        health.OnDeath.AddListener(() => deaths++);
        Hit(500);
        Assert.IsTrue(health.IsDead);
        Assert.AreEqual(0, Hit(500));
        Assert.AreEqual(1, deaths);
    }

    [Test]
    public void Heal_IsCappedAtMax_AndIgnoredWhenDead()
    {
        Hit(30);
        health.Heal(1000);
        Assert.AreEqual(100, health.HP);
        Hit(500);
        int hp = health.HP;
        health.Heal(50);
        Assert.AreEqual(hp, health.HP);
    }

    [Test]
    public void HealingBlocked_StopsHealing()
    {
        Hit(30);
        health.BlockHealing(true);
        health.Heal(20);
        Assert.AreEqual(70, health.HP);
        health.BlockHealing(false);
        health.Heal(20);
        Assert.AreEqual(90, health.HP);
    }

    [Test]
    public void LoseHealth_NeverKills()
    {
        health.LoseHealth(1000);
        Assert.AreEqual(1, health.HP);
        Assert.IsFalse(health.IsDead);
    }
}
