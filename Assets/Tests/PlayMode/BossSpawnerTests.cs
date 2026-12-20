using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
#endif

/// <summary>
/// The boss intro in Scenes/TestArena.unity: controls locked, camera to the boss, boss drops in frozen and
/// invincible, health bar fills, camera back, then the boss fights and the controls return.
/// </summary>
public class BossSpawnerTests
{
    const string ScenePath = "Assets/Scenes/TestArena.unity";
    const string SpawnerPath = "Assets/Prefabs/RoomObjects/BossSpawner.prefab";

    TestArena arena;
    BossSpawner spawner;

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
        arena.GodMode = true;
    }

    [UnityTearDown]
    public IEnumerator Cleanup()
    {
        Time.timeScale = 1;
        if (spawner)
        {
            if (spawner.Boss) Object.Destroy(spawner.Boss.gameObject);
            if (spawner.HealthBar) Object.Destroy(spawner.HealthBar.gameObject);
            Object.Destroy(spawner.gameObject);
        }
        yield return null;
    }

    BossSpawner MakeSpawner()
    {
#if UNITY_EDITOR
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SpawnerPath);
        Assert.IsNotNull(prefab, $"missing {SpawnerPath}");
        Vector2 at = (Vector2)arena.Player.transform.position + Vector2.right * 8;
        spawner = Object.Instantiate(prefab, at, Quaternion.identity).GetComponent<BossSpawner>();
        return spawner;
#else
        Assert.Ignore("needs the editor");
        return null;
#endif
    }

    static IEnumerator WaitFor(System.Func<bool> condition, float seconds)
    {
        for (float t = 0; t < seconds && !condition(); t += Time.deltaTime) yield return null;
    }

    static float CameraDistanceTo(Vector2 point) => Vector2.Distance(MainCamera.Instance.transform.position, point);

    [UnityTest]
    public IEnumerator Intro_LocksInput_ShowsTheBoss_ThenHandsControlBack()
    {
        BossSpawner boss = MakeSpawner();
        PlayerInputManager input = Object.FindAnyObjectByType<PlayerInputManager>();
        Assert.IsNotNull(input, "no PlayerInputManager in the arena");
        Assert.IsNotNull(MainCamera.Instance, "no MainCamera in the arena");
        Vector2 spot = boss.transform.position;

        boss.StartIntro();
        yield return null;
        Assert.IsTrue(boss.IsPlayingIntro, "intro didn't start");
        Assert.IsTrue(input.IsInputLocked, "controls not locked");

        yield return WaitFor(() => CameraDistanceTo(spot) < 0.3f, 4);
        Assert.Less(CameraDistanceTo(spot), 0.3f, "camera never reached the boss");
        Assert.IsTrue(input.IsInputLocked, "controls came back too early");

        yield return WaitFor(() => boss.Boss, 2);
        Assert.IsNotNull(boss.Boss, "boss never appeared");
        Assert.IsTrue(boss.Boss.IsBoss, "spawned enemy isn't marked as a boss");
        Assert.IsFalse(boss.Boss.enabled, "boss acting during the intro");
        Assert.IsTrue(boss.Boss.GetComponent<Health>().IsInvincible, "boss can be hit during the intro");

        yield return WaitFor(() => boss.HealthBar && boss.HealthBar.IsRevealed, 4);
        Assert.IsTrue(boss.HealthBar && boss.HealthBar.IsRevealed, "health bar never showed");
        Assert.AreEqual(1, boss.HealthBar.DisplayedFill, 0.01f, "health bar didn't fill");
        Assert.IsTrue(boss.IsPlayingIntro && input.IsInputLocked, "intro ended before the bar was seen");

        yield return WaitFor(() => !boss.IsPlayingIntro, 5);
        Assert.IsFalse(boss.IsPlayingIntro, "intro never finished");
        Assert.IsFalse(input.IsInputLocked, "controls not given back");
        Assert.IsFalse(MainCamera.Instance.IsCinematic, "camera still in the cutscene");
        Assert.Less(Vector2.Distance(MainCamera.Instance.FollowPosition, MainCamera.Instance.transform.position), 0.6f, "camera didn't come back to the player");
        Assert.IsTrue(boss.Boss.enabled, "boss never woke up");
        Assert.IsFalse(boss.Boss.GetComponent<Health>().IsInvincible, "boss still invincible");
    }

    [UnityTest]
    public IEnumerator SecondStart_DoesNotSpawnAnotherBoss()
    {
        BossSpawner boss = MakeSpawner();
        int enemiesBefore = Object.FindObjectsByType<Enemy>().Length;
        Time.timeScale = 4;
        boss.StartIntro();
        boss.StartIntro();
        yield return WaitFor(() => !boss.IsPlayingIntro, 10);
        Assert.AreEqual(1, Object.FindObjectsByType<BossHealthBar>().Length, "more than one boss bar");
        Assert.AreEqual(enemiesBefore + 1, Object.FindObjectsByType<Enemy>().Length, "more than one boss");
    }

    [UnityTest]
    public IEnumerator KillingTheBoss_RemovesTheHealthBar()
    {
        BossSpawner boss = MakeSpawner();
        Time.timeScale = 4;
        boss.StartIntro();
        yield return WaitFor(() => !boss.IsPlayingIntro, 10);
        Time.timeScale = 1;
        Assert.IsNotNull(boss.HealthBar);

        HitReceiver.Of(boss.Boss).ReceiveHit(new AttackData(Element.Physical, boss.transform.position, 1000000, 0, 0));
        yield return WaitFor(() => !boss.HealthBar, 4);
        Assert.IsTrue(!boss.HealthBar, "health bar still up after the boss died");
    }

    [UnityTest]
    public IEnumerator RemovingTheSpawnerMidIntro_GivesControlBack()
    {
        BossSpawner boss = MakeSpawner();
        PlayerInputManager input = Object.FindAnyObjectByType<PlayerInputManager>();
        boss.StartIntro();
        yield return new WaitForSeconds(0.8f);
        Assert.IsTrue(input.IsInputLocked);

        Object.Destroy(boss.gameObject);
        yield return null;
        Assert.IsFalse(input.IsInputLocked, "player left locked out");
        Assert.IsFalse(MainCamera.Instance.IsCinematic, "camera left in the cutscene");
    }
}
