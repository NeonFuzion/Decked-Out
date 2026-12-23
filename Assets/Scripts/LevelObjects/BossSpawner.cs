using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Brings in a room's boss with a short cutscene when the player enters (the room's combat start):
/// 1. the player's controls are locked and the camera glides from the player to the spawner;
/// 2. the boss drops in, lands with a shake and a shockwave, and settles;
/// 3. the boss health bar slides in and charges up;
/// 4. the camera glides back to the player, then the boss wakes up and the controls come back.
/// The boss can't be hurt and doesn't act until the cutscene ends. Its death counts toward the room's
/// enemy quota, so the gates open when it falls. A spawner whose boss has been beaten does nothing.
/// </summary>
public class BossSpawner : RoomObject
{
    [Tooltip("Plays the boss intro when the room's fight starts (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [Header("Boss")]
    [SerializeField] GameObject bossPrefab;
    [Tooltip("Name on the health bar. Empty uses the prefab's name, spaced out (SlimeDryad -> Slime Dryad).")]
    [SerializeField] string bossName;
    [Tooltip("Optional smaller text after the name on the health bar.")]
    [SerializeField] string bossTitle;

    [Header("Camera")]
    [Tooltip("Seconds the player sees the room before the camera moves.")]
    [SerializeField] float startDelay = 0.4f;
    [SerializeField] float panToBossDuration = 1.2f;
    [Tooltip("Seconds the camera waits on the empty spawn point before the boss appears.")]
    [SerializeField] float holdBeforeActivate = 0.35f;
    [Tooltip("Seconds the camera stays on the boss after its health bar has filled.")]
    [SerializeField] float holdAfterHealthBar = 0.7f;
    [SerializeField] float panBackDuration = 0.9f;

    [Header("Activation")]
    [Tooltip("How far above its spot the boss drops in from.")]
    [SerializeField] float dropHeight = 7f;
    [SerializeField] float dropDuration = 0.5f;
    [SerializeField] float landShake = 0.45f;
    [SerializeField] float landShakeDuration = 0.45f;
    [Tooltip("Seconds of squash and stretch after landing.")]
    [SerializeField] float settleDuration = 0.45f;
    [SerializeField] float shockwaveRadius = 4f;
    [SerializeField] Color shockwaveColor = new (1f, 0.95f, 0.8f, 0.9f);
    [Tooltip("Optional effect prefab played where the boss lands (destroyed after Effect Lifetime).")]
    [SerializeField] GameObject activationEffect;
    [SerializeField] float effectLifetime = 3f;

    [Header("Events")]
    [SerializeField] UnityEvent onIntroStarted;
    [Tooltip("The boss has landed (sounds, music change).")]
    [SerializeField] UnityEvent onBossActivated;
    [Tooltip("The player has control again and the boss is fighting.")]
    [SerializeField] UnityEvent onIntroFinished;

    DungeonGenerator dungeonGenerator;
    BossSpawnerData spawnerData;
    PlayerInputManager input;
    MainCamera cam;
    Health bossHealth;

    public GameObject BossPrefab => bossPrefab;
    /// <summary>The spawned boss, once it has appeared.</summary>
    public Enemy Boss { get; private set; }
    public BossHealthBar HealthBar { get; private set; }
    public bool IsPlayingIntro { get; private set; }
    public bool HasSpawned { get; private set; }
    public string BossName => !string.IsNullOrEmpty(bossName) ? bossName
        : bossPrefab ? System.Text.RegularExpressions.Regex.Replace(bossPrefab.name, "(?<=[a-z])(?=[A-Z])", " ") : "Boss";

    public override RoomObjectData Initialize(DungeonGenerator dungeonGenerator) => new BossSpawnerData(true);

    public override void LoadData(RoomObjectData roomObjectData, DungeonGenerator dungeonGenerator)
    {
        if (dungeonGenerator is null) throw new System.ArgumentNullException(nameof(dungeonGenerator));
        this.dungeonGenerator = dungeonGenerator;
        spawnerData = roomObjectData as BossSpawnerData;
        if (spawnerData == null || !spawnerData.IsActive) return;

        dungeonGenerator.IsRoomCleared = false;
        dungeonGenerator.IncrementEnemyQuota();
        combatState.SubscribeStarted(StartIntro);
    }

    void OnDestroy()
    {
        if (combatState) combatState.UnsubscribeStarted(StartIntro);
        if (IsPlayingIntro) FinishIntro();   // never leave the player locked out
    }

    /// <summary>Spawns the boss with its cutscene. Called when the room's combat starts; does nothing a second time.</summary>
    public void StartIntro()
    {
        if (combatState) combatState.UnsubscribeStarted(StartIntro);
        if (HasSpawned || !bossPrefab) return;
        HasSpawned = true;
        if (spawnerData != null) spawnerData.IsActive = false;
        StartCoroutine(Intro());
    }

    IEnumerator Intro()
    {
        IsPlayingIntro = true;
        input = FindAnyObjectByType<PlayerInputManager>();
        cam = MainCamera.Instance;
        if (input) input.LockInput();
        onIntroStarted?.Invoke();

        // The player has just been moved into the room: start the shot from them.
        yield return null;
        if (cam) cam.SnapToTarget();
        yield return new WaitForSeconds(startDelay);

        if (cam) yield return cam.PanTo(transform.position, panToBossDuration);
        yield return new WaitForSeconds(holdBeforeActivate);

        SpawnBoss();
        yield return Activate();
        onBossActivated?.Invoke();

        HealthBar = BossHealthBar.Show(bossHealth, BossName, bossTitle);
        while (HealthBar && !HealthBar.IsRevealed) yield return null;
        yield return new WaitForSeconds(holdAfterHealthBar);

        if (cam) yield return cam.ReturnToTarget(panBackDuration);
        FinishIntro();
        onIntroFinished?.Invoke();
    }

    void SpawnBoss()
    {
        GameObject boss = Instantiate(bossPrefab, transform.position, Quaternion.identity);
        Boss = boss.GetComponent<Enemy>();
        // Disabled before its first frame, so its AI (and Start) wait for the end of the cutscene.
        if (Boss) Boss.enabled = false;

        bossHealth = boss.GetComponent<Health>();
        if (!bossHealth) return;
        bossHealth.SetInvincibility(true);
        if (dungeonGenerator) bossHealth.OnDeath.AddListener(dungeonGenerator.IncrementCurrentEnemyQuota);
    }

    /// <summary>The boss drops onto its spot, the camera shakes, a shockwave rings out, and it squashes and settles.</summary>
    IEnumerator Activate()
    {
        if (!Boss && !bossHealth) yield break;
        Transform boss = (Boss ? Boss.transform : bossHealth.transform);
        Vector3 land = transform.position;
        Vector3 baseScale = boss.localScale;

        SpriteRenderer[] sprites = boss.GetComponentsInChildren<SpriteRenderer>();
        Color[] colors = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) colors[i] = sprites[i].color;

        Rigidbody2D body = boss.GetComponent<Rigidbody2D>();
        bool simulated = body && body.simulated;
        if (body) body.simulated = false;

        for (float t = 0; t < dropDuration; t += Time.deltaTime)
        {
            if (!boss) yield break;
            float k = t / dropDuration;
            boss.position = land + Vector3.up * dropHeight * (1 - k * k);   // speeds up as it falls
            SetAlpha(sprites, colors, Mathf.Clamp01(k * 2.5f));
            boss.localScale = new Vector3(baseScale.x * 0.85f, baseScale.y * 1.15f, baseScale.z);   // stretched by the fall
            yield return null;
        }
        if (!boss) yield break;
        boss.position = land;
        SetAlpha(sprites, colors, 1);
        if (body)
        {
            body.simulated = simulated;
            body.position = land;
        }

        if (cam) cam.Shake(landShake, landShakeDuration);
        StartCoroutine(Shockwave(land, sprites.Length > 0 ? sprites[0] : null));
        if (activationEffect) Destroy(Instantiate(activationEffect, land, Quaternion.identity), effectLifetime);

        for (float t = 0; t < settleDuration; t += Time.deltaTime)
        {
            if (!boss) yield break;
            float k = t / settleDuration;
            float wobble = 0.3f * Mathf.Exp(-5 * k) * Mathf.Cos(k * Mathf.PI * 4);
            boss.localScale = new Vector3(baseScale.x * (1 + wobble), baseScale.y * (1 - wobble), baseScale.z);
            yield return null;
        }
        if (boss) boss.localScale = baseScale;
    }

    static void SetAlpha(SpriteRenderer[] sprites, Color[] colors, float alpha)
    {
        for (int i = 0; i < sprites.Length; i++)
        {
            if (!sprites[i]) continue;
            Color c = colors[i];
            c.a *= alpha;
            sprites[i].color = c;
        }
    }

    /// <summary>An expanding, fading ring on the ground where the boss landed.</summary>
    IEnumerator Shockwave(Vector3 center, SpriteRenderer under)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (!shader) shader = Shader.Find("Sprites/Default");
        if (!shader || shockwaveRadius <= 0) yield break;

        const int Points = 48;
        const float Duration = 0.5f;
        var ring = new GameObject("BossShockwave").AddComponent<LineRenderer>();
        ring.transform.position = center;
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.positionCount = Points;
        ring.material = new Material(shader);
        if (under)
        {
            ring.sortingLayerID = under.sortingLayerID;
            ring.sortingOrder = under.sortingOrder - 1;
        }

        for (float t = 0; t < Duration; t += Time.deltaTime)
        {
            float k = 1 - Mathf.Pow(1 - t / Duration, 2);
            float radius = Mathf.Lerp(0.3f, shockwaveRadius, k);
            for (int i = 0; i < Points; i++)
            {
                float a = i * Mathf.PI * 2 / Points;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a), Mathf.Sin(a) * 0.6f) * radius);   // flattened: lies on the floor
            }
            ring.widthMultiplier = Mathf.Lerp(0.4f, 0.05f, k);
            Color c = shockwaveColor;
            c.a *= 1 - k;
            ring.startColor = ring.endColor = c;
            yield return null;
        }
        Destroy(ring.material);
        Destroy(ring.gameObject);
    }

    /// <summary>The boss starts fighting and the player gets control back.</summary>
    void FinishIntro()
    {
        IsPlayingIntro = false;
        if (Boss) Boss.enabled = true;
        if (bossHealth) bossHealth.SetInvincibility(false);
        if (cam && cam.IsCinematic) cam.Release();
        if (input) input.UnlockInput();
        input = null;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.9f, 0.2f, 0.2f, 0.8f);
        Gizmos.DrawWireSphere(transform.position, 1.5f);
        Gizmos.DrawLine(transform.position + Vector3.left * 0.5f, transform.position + Vector3.right * 0.5f);
        Gizmos.DrawLine(transform.position + Vector3.down * 0.5f, transform.position + Vector3.up * 0.5f);
    }
}

public class BossSpawnerData : RoomObjectData
{
    public BossSpawnerData(bool isActive) : base(isActive) { }
}
