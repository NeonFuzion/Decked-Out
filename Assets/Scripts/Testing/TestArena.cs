using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sandbox controls for the TestArena scene (built by Tools > Decked-Out > Build Test Arena), used by hand and by
/// the PlayMode tests. F1 toggles an on-screen panel to equip any skill in any slot, spawn enemies at the cursor,
/// refill the player, toggle god mode, freeze enemy AI, kill or clear enemies and change game speed.
/// </summary>
public class TestArena : MonoBehaviour
{
    [Tooltip("Raised after Equip and Unequip so the UI and skill bar refresh (ScriptableObjects/Events/InventoryUpdated).")]
    [SerializeField] VoidEventChannelSO inventoryUpdated;
    public static TestArena Instance { get; private set; }

    [SerializeField] List<SkillTomeSO> skillTomes = new ();
    [SerializeField] List<GameObject> enemyPrefabs = new ();
    [Tooltip("Show the panel when the scene starts (F1 toggles it).")]
    [SerializeField] bool showPanel = true;
    [Tooltip("Spawned enemies stand still and don't attack (their Health, stagger and debuffs still work).")]
    [SerializeField] bool freezeEnemies;

    readonly List<Enemy> spawned = new ();
    Player player;
    int selectedSlot;
    bool godMode;
    Vector2 skillScroll;
    string filter = "";

    public Player Player => player ? player : player = FindAnyObjectByType<Player>();
    /// <summary>The player's Inventory, where Equip and Unequip put skill tomes.</summary>
    Inventory PlayerInventory => Player ? Player.GetComponent<Inventory>() : null;
    public IReadOnlyList<SkillTomeSO> SkillTomes => skillTomes;
    public IReadOnlyList<GameObject> EnemyPrefabs => enemyPrefabs;
    public IReadOnlyList<Enemy> Spawned => spawned;

    public bool FreezeEnemies
    {
        get => freezeEnemies;
        set
        {
            freezeEnemies = value;
            foreach (Enemy enemy in spawned) if (enemy && !enemy.IsDying) SetFrozen(enemy, value);
        }
    }

    public bool GodMode
    {
        get => godMode;
        set
        {
            godMode = value;
            if (Player && Player.TryGetComponent(out Health health)) health.SetInvincibility(value);
        }
    }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1;
    }

    void Update()
    {
        if (UnityEngine.InputSystem.Keyboard.current?.f1Key.wasPressedThisFrame == true) showPanel = !showPanel;
        spawned.RemoveAll(e => !e);
    }

    // ------------------------------------------------------------------ API (also used by the PlayMode tests)

    /// <summary>Puts a skill in hotbar slot 0-3 (Q, E, R, F), replacing what was there.</summary>
    public void Equip(SkillTomeSO tome, int slot)
    {
        Inventory inventory = PlayerInventory;
        if (!inventory || !tome || slot < 0 || slot > 3) return;
        int index = EquipmentSO.GetEquipmentIndex(tome) + slot;
        inventory.RemoveEquipmentAtIndex(index);
        inventory.AddEquipmentAtIndex(new SkillTome(tome), index, out _, allowDuplicates: true);
        inventory.UpdateInventory();
        if (inventoryUpdated) inventoryUpdated.Raise();
        ResetCooldowns();
    }

    public void Unequip(int slot)
    {
        Inventory inventory = PlayerInventory;
        if (!inventory || slot < 0 || slot > 3) return;
        inventory.RemoveEquipmentAtIndex(4 + slot);
        inventory.UpdateInventory();
        if (inventoryUpdated) inventoryUpdated.Raise();
    }

    /// <summary>Spawns an enemy; it is frozen if Freeze Enemies is on.</summary>
    public Enemy Spawn(GameObject prefab, Vector2 position)
    {
        if (!prefab) return null;
        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        Enemy enemy = go.GetComponent<Enemy>();
        if (!enemy) return null;
        spawned.Add(enemy);
        if (freezeEnemies) StartCoroutine(FreezeAfterStart(enemy));
        return enemy;
    }

    public Enemy Spawn(string prefabName, Vector2 position) => Spawn(enemyPrefabs.Find(p => p && p.name == prefabName), position);

    /// <summary>Full HP, full mana, no cooldowns, no debuffs.</summary>
    public void RefillPlayer()
    {
        if (!Player) return;
        if (Player.TryGetComponent(out Health health)) health.Heal(100000);
        Player.SetMana(Player.MaxMana);
        Player.IncrementResource(CombatResource.Soul, 100000);        // Haunted skills
        Player.IncrementResource(CombatResource.Adrenaline, 100000);  // Chained skills
        if (Player.DebuffManager) Player.DebuffManager.ClearDebuffs();
        ResetCooldowns();
    }

    public void ResetCooldowns()
    {
        if (!Player || !Player.TryGetComponent(out HotbarManager hotbar)) return;
        for (int i = 0; i < 4; i++) hotbar.SetSkillCooldown(i, 0);
        hotbar.ReduceCooldowns(1);
    }

    public void KillAll()
    {
        foreach (Enemy enemy in spawned.ToArray())
        {
            if (!enemy || enemy.IsDying || !enemy.TryGetComponent(out Health health)) continue;
            HitReceiver.Of(enemy)?.ReceiveHit(new AttackData(null, enemy.transform.position, health.HP * 100 + 1000, 0, 0));
        }
    }

    public void ClearEnemies()
    {
        foreach (Enemy enemy in spawned) if (enemy) Destroy(enemy.gameObject);
        spawned.Clear();
    }

    IEnumerator FreezeAfterStart(Enemy enemy)
    {
        yield return null;   // let Enemy.Start set up its bar and death handling first
        if (enemy && freezeEnemies) SetFrozen(enemy, true);
    }

    static void SetFrozen(Enemy enemy, bool frozen)
    {
        if (enemy.enabled == !frozen) return;
        enemy.enabled = !frozen;
        if (!enemy.TryGetComponent(out Movement movement)) return;
        movement.SetMovement(Vector2.zero);
        if (frozen) movement.AddLock();
        else movement.RemoveLock();
    }

    Vector2 CursorWorld()
    {
        Camera cam = Camera.main;
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (!cam || mouse == null) return Player ? (Vector2)Player.transform.position + Vector2.right * 3 : Vector2.zero;
        Vector3 p = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        return p;
    }

    // ------------------------------------------------------------------ panel

    void OnGUI()
    {
        if (!showPanel) return;
        GUILayout.BeginArea(new Rect(10, 120, 260, Screen.height - 130), GUI.skin.box);
        GUILayout.Label("<b>Test Arena</b>  (F1 hides)");

        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Refill")) RefillPlayer();
        GodMode = GUILayout.Toggle(GodMode, "God");
        FreezeEnemies = GUILayout.Toggle(FreezeEnemies, "Freeze AI");
        GUILayout.EndHorizontal();

        GUILayout.BeginHorizontal();
        GUILayout.Label($"Speed {Time.timeScale:0.00}", GUILayout.Width(80));
        Time.timeScale = GUILayout.HorizontalSlider(Time.timeScale, 0.1f, 2f);
        GUILayout.EndHorizontal();

        GUILayout.Label("Spawn at cursor:");
        foreach (GameObject prefab in enemyPrefabs)
            if (prefab && GUILayout.Button(prefab.name)) Spawn(prefab, CursorWorld());
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Kill all")) KillAll();
        if (GUILayout.Button("Clear")) ClearEnemies();
        GUILayout.EndHorizontal();

        GUILayout.Label("Equip skill in slot:");
        selectedSlot = GUILayout.Toolbar(selectedSlot, new[] { "Q", "E", "R", "F" });
        filter = GUILayout.TextField(filter);
        skillScroll = GUILayout.BeginScrollView(skillScroll);
        foreach (SkillTomeSO tome in skillTomes)
        {
            if (!tome) continue;
            if (filter.Length > 0 && tome.name.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
            if (GUILayout.Button(tome.name)) Equip(tome, selectedSlot);
        }
        GUILayout.EndScrollView();
        GUILayout.EndArea();
    }
}
