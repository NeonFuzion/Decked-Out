using NUnit.Framework;
using UnityEngine;

/// <summary>Movement locks (stuns, roots, staggers, skills) stack and never go below zero.</summary>
public class MovementTests
{
    GameObject go;
    Movement movement;

    [SetUp]
    public void SetUp()
    {
        go = new GameObject("Movement Test", typeof(Rigidbody2D));
        movement = go.AddComponent<Movement>();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(go);

    [Test]
    public void Locks_Stack()
    {
        movement.AddLock();
        movement.AddLock();
        movement.RemoveLock();
        Assert.IsTrue(movement.IsLocked);
        movement.RemoveLock();
        Assert.IsFalse(movement.IsLocked);
    }

    [Test]
    public void ExtraRemoveLock_DoesNotUnderflow()
    {
        movement.RemoveLock();
        movement.AddLock();
        Assert.IsTrue(movement.IsLocked);
    }

    [Test]
    public void SpeedMultiplier_NeverNegative()
    {
        movement.SetSpeedMultiplier(-2);
        Assert.AreEqual(0, movement.SpeedMultiplier);
    }
}
