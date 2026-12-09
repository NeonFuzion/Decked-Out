using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// Gameplay tests in Scenes/TestArena.unity (Tools > Decked-Out > Build Test Arena makes it).
/// Each test loads the arena fresh, with god mode on, and spawns its own enemies 3 units from the player.
/// </summary>
public class ArenaTests
{
    const string ScenePath = "Assets/Scenes/TestArena.unity";

    TestArena arena;

    [UnitySetUp]
    public IEnumerator LoadArena()
    {
#if UNITY_EDITOR
        yield return EditorSceneManager.LoadSceneAsyncInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#else
        yield return SceneManager.LoadSceneAsync("TestArena");
#endif
        yield return null;
        yield return null;
        arena = TestArena.Instance;
        Assert.IsNotNull(arena, "TestArena not found; run Tools > Decked-Out > Build Test Arena");
        Assert.IsNotNull(arena.Player, "no Player in the arena");
        arena.GodMode = true;
        arena.RefillPlayer();
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        MainCamera.AimOverride = null;
        Time.timeScale = 1;
        if (arena) arena.ClearEnemies();
        yield return null;
    }

    Vector2 PlayerPos => arena.Player.transform.position;

    Enemy SpawnNearPlayer(string prefab)
    {
        Enemy enemy = arena.Spawn(prefab, PlayerPos + Vector2.right * 3);
        Assert.IsNotNull(enemy, $"couldn't spawn {prefab}");
        return enemy;
    }

    /// <summary>Prototype enemies from early testing, not part of the game.</summary>
    static readonly string[] EarlyTestEnemies = { "Skeleton", "CubeMachine" };

    static IEnumerable<string> EnemyNames()
    {
#if UNITY_EDITOR
        return AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs/Enemies" })
            .Select(g => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(p => p && p.GetComponent<Enemy>() && !EarlyTestEnemies.Contains(p.name))
            .Select(p => p.name).OrderBy(n => n);
#else
        return new string[0];
#endif
    }

    static ControlDebuff StunDebuff()
    {
#if UNITY_EDITOR
        return AssetDatabase.FindAssets("t:ControlDebuff")
            .Select(g => AssetDatabase.LoadAssetAtPath<ControlDebuff>(AssetDatabase.GUIDToAssetPath(g)))
            .FirstOrDefault(d => d && d.Effect == ControlEffect.Stunned);
#else
        return null;
#endif
    }

    // ------------------------------------------------------------------ enemies

    [UnityTest]
    public IEnumerator StunnedEnemy_DoesNotMove([ValueSource(nameof(EnemyNames))] string enemyName)
    {
        Enemy enemy = SpawnNearPlayer(enemyName);
        yield return new WaitForSeconds(0.5f);
        if (!enemy) Assert.Inconclusive($"{enemyName} was gone before it could be stunned");

        ControlDebuff stun = StunDebuff();
        Assert.IsNotNull(stun, "no Control debuff asset with Stunned");
        Assert.IsTrue(enemy.TryGetComponent(out DebuffManager debuffs), "enemy has no DebuffManager");
        debuffs.InflictDebuff(stun, 3, 1);

        yield return new WaitForSeconds(0.25f);   // let any knockback or leap settle
        Vector2 start = enemy.transform.position;
        yield return new WaitForSeconds(1.5f);
        Assert.IsTrue(enemy.IsStunned, "stun ended early");
        Assert.Less(Vector2.Distance(start, enemy.transform.position), 0.1f, $"{enemyName} moved while stunned");
    }

    [UnityTest]
    public IEnumerator Stagger_WaitsForTheBarBeforeStunning()
    {
        arena.FreezeEnemies = true;
        Enemy enemy = SpawnNearPlayer("TreeSpirit");
        yield return null;
        yield return null;

        HitReceiver.Of(enemy).ReceiveHit(new AttackData(Element.Physical, PlayerPos, 1, 100000, 0));
        Assert.IsFalse(enemy.IsStaggered, "staggered on the same frame as the hit");
        yield return new WaitForSeconds(0.1f);
        Assert.IsFalse(enemy.IsStaggered, "staggered before the bar could drain");
        yield return new WaitForSeconds(0.4f);
        Assert.IsTrue(enemy.IsStaggered, "never staggered");
    }

    [UnityTest]
    public IEnumerator KilledEnemy_WaitsForTheBar_ThenIsRemoved()
    {
        arena.FreezeEnemies = true;
        Enemy enemy = SpawnNearPlayer("TreeSpirit");
        yield return null;
        yield return null;

        HitReceiver.Of(enemy).ReceiveHit(new AttackData(Element.Physical, PlayerPos, 100000, 0, 0));
        Assert.IsTrue(enemy.IsDying, "not dying after a lethal hit");
        yield return new WaitForSeconds(0.1f);
        Assert.IsTrue(enemy, "removed before the bar could drain");

        HitResult late = HitReceiver.Of(enemy).ReceiveHitDetailed(new AttackData(Element.Physical, PlayerPos, 10, 10, 0));
        Assert.IsFalse(late.Any, "a dying enemy still took a hit");

        yield return new WaitForSeconds(0.6f);
        Assert.IsTrue(!enemy, "still there after the death delay");
    }

    // ------------------------------------------------------------------ skills

    static IEnumerable<string> SkillNames()
    {
#if UNITY_EDITOR
        return AssetDatabase.FindAssets("t:SkillTomeSO")
            .Select(g => AssetDatabase.LoadAssetAtPath<SkillTomeSO>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(t => t).Select(t => t.name).OrderBy(n => n);
#else
        return new string[0];
#endif
    }

    /// <summary>
    /// Casts every skill at a frozen enemy: press, hold briefly, release, wait for the cast to end.
    /// Any exception or error log fails the test (the test runner treats logged errors as failures).
    /// </summary>
    [UnityTest]
    public IEnumerator Skill_CastsWithoutErrors([ValueSource(nameof(SkillNames))] string skillName)
    {
        SkillTomeSO tome = arena.SkillTomes.FirstOrDefault(t => t && t.name == skillName);
        Assert.IsNotNull(tome, $"{skillName} isn't in the arena's list; rebuild the arena");

        arena.FreezeEnemies = true;
        Enemy enemy = SpawnNearPlayer("TreeSpirit");
        yield return null;
        yield return null;
        MainCamera.AimOverride = enemy.transform.position;
        // Stunned, so skills that need a stunned target (Execute) can start too.
        if (enemy.TryGetComponent(out DebuffManager enemyDebuffs) && StunDebuff()) enemyDebuffs.InflictDebuff(StunDebuff(), 30, 1);

        arena.Equip(tome, 0);
        arena.RefillPlayer();
        yield return null;

        HotbarManager hotbar = arena.Player.GetComponent<HotbarManager>();
        SkillManager skills = arena.Player.SkillManager;
        bool started = false;
        skills.SkillStarted += _ => started = true;

        hotbar.ActivateSkill(0, InputActionPhase.Started);
        if (!started)
        {
            // Dash-triggered skills (Vanish) don't start from the key.
            arena.Player.OnDash();
        }
        yield return new WaitForSeconds(0.6f);
        hotbar.ActivateSkill(0, InputActionPhase.Canceled);

        // Toggle skills (Warp) last until recast: press again if it's still going.
        yield return new WaitForSeconds(1f);
        if (skills.IsCasting && skills.ActiveSkill == tome)
        {
            hotbar.ActivateSkill(0, InputActionPhase.Started);
            hotbar.ActivateSkill(0, InputActionPhase.Canceled);
        }

        float waited = 0;
        while (skills.IsCasting && waited < 8)
        {
            waited += Time.deltaTime;
            yield return null;
        }
        if (skills.IsCasting) skills.EndSkill();
        yield return new WaitForSeconds(0.3f);

        Assert.IsTrue(started, $"{skillName} didn't start");
        Assert.Less(waited, 8, $"{skillName} was still casting after 8 seconds");
    }
}
