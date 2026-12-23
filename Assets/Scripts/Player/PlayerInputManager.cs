using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class PlayerInputManager : MonoBehaviour, PlayerInputConfig.ICombatActions, PlayerInputConfig.IMenuActions, PlayerInputConfig.IDialogueActions, PlayerInputConfig.IPlayerActions
{
    [Tooltip("Sprinting only works out of combat (ScriptableObjects/Events/CombatState).")]
    [SerializeField] CombatStateSO combatState;
    [Tooltip("Closes menus and gives the controls back when raised, e.g. by the map after fast travel (ScriptableObjects/Events/QuitMenuRequested).")]
    [SerializeField] VoidEventChannelSO quitMenuRequested;
    [SerializeField] UnityEvent onAttack, onDash, onInventory, onMenu, onQuit, onMap, onDialogue, onContinue, onUseConsumable, onMouseDown, onMouseUp;
    [SerializeField] UnityEvent<int> onHotbar;
    [SerializeField] UnityEvent<int, InputActionPhase> onSkill;
    [SerializeField] UnityEvent<Vector2> onMovement, onMouse;

    PlayerInputConfig config;
    Player player;
    int inputLocks;
    // Dash always fires on press. Out of combat, keeping it held turns into a sprint once the dash is over.
    const float SprintDelay = 0.2f;   // never sprint sooner than this after the press, even if no dash happened
    float dashPressedAt;
    bool dashHeld;
    bool[] mapsBeforeLock;

    /// <summary>True while a cutscene holds the controls (LockInput).</summary>
    public bool IsInputLocked => inputLocks > 0;

    /// <summary>
    /// Takes every control away from the player (cutscenes): all action maps are turned off, which also
    /// releases held keys, and the player stops moving. Locks stack; UnlockInput gives back what was on before.
    /// </summary>
    public void LockInput()
    {
        if (inputLocks++ > 0) return;
        mapsBeforeLock = new[] { config.Player.enabled, config.Combat.enabled, config.Menu.enabled, config.Dialogue.enabled };
        config.Player.Disable();
        config.Combat.Disable();
        config.Menu.Disable();
        config.Dialogue.Disable();
        onMovement?.Invoke(Vector2.zero);
    }

    public void UnlockInput()
    {
        if (inputLocks == 0 || --inputLocks > 0) return;
        if (mapsBeforeLock[0]) config.Player.Enable();
        if (mapsBeforeLock[1]) config.Combat.Enable();
        if (mapsBeforeLock[2]) config.Menu.Enable();
        if (mapsBeforeLock[3]) config.Dialogue.Enable();
    }

    void OnDestroy() => config?.Dispose();

    void OnEnable()
    {
        if (quitMenuRequested) quitMenuRequested.Subscribe(QuitSetup);
    }

    void OnDisable()
    {
        if (quitMenuRequested) quitMenuRequested.Unsubscribe(QuitSetup);
    }

    void Awake()
    {
        player = GetComponent<Player>();
        config = new ();
        config.Menu.SetCallbacks(this);
        config.Combat.SetCallbacks(this);
        config.Player.SetCallbacks(this);

        config.Combat.Enable();
        config.Player.Enable();
    }

    // Start is called before the first frame update
    void Start()
    {

    }

    // Update is called once per frame
    void Update()
    {
        if (!player) return;
        bool sprint = dashHeld && !(combatState && combatState.InCombat) && !player.IsDashing && Time.unscaledTime - dashPressedAt >= SprintDelay;
        player.SetSprinting(sprint);
    }

    bool IsClicked(InputAction.CallbackContext context)
    {
        return context.phase == InputActionPhase.Started;
    }

    void OnHotbar(InputAction.CallbackContext context, int index)
    {
        if (!IsClicked(context)) return;
        onHotbar?.Invoke(index);
    }

    void OnSkill(InputAction.CallbackContext context, int index)
    {
        onSkill?.Invoke(index, context.phase);
    }

    public void OnAttack(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        onAttack?.Invoke();
    }

    /// <summary>
    /// Dash: always dashes the moment it's pressed. Out of combat, holding it past the dash then sprints until
    /// it's released (see Update).
    /// </summary>
    public void OnDash(InputAction.CallbackContext context)
    {
        if (IsClicked(context))
        {
            dashHeld = true;
            dashPressedAt = Time.unscaledTime;
            onDash?.Invoke();
        }
        else if (context.canceled) dashHeld = false;
    }

    public void OnInventory(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        InventorySetup();
    }

    public void InventorySetup()
    {
        MenuSetup();
        onInventory?.Invoke();
    }

    public void OnMenu(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        MenuSetup();
        onMenu?.Invoke();
    }

    public void MenuSetup()
    {
        config.Player.Disable();
        config.Combat.Disable();
        config.Menu.Enable();
    }

    public void OnMovement(InputAction.CallbackContext context)
    {
        onMovement?.Invoke(context.ReadValue<Vector2>());
    }

    public void OnQuit(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        QuitSetup();
    }

    public void QuitSetup()
    {
        config.Player.Enable();
        config.Combat.Enable();
        config.Menu.Disable();
        onQuit?.Invoke();
    }

    public void OnMap(InputAction.CallbackContext context)
    {
        MenuSetup();
        onMap?.Invoke();
    }

    public void OnContinue(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        onContinue?.Invoke();
    }

    public void StartDialogue()
    {
        config.Player.Disable();
        config.Combat.Disable();
        config.Menu.Disable();
        config.Dialogue.Enable();
    }

    public void OnMouse(InputAction.CallbackContext context)
    {
        Vector2 position = context.ReadValue<Vector2>();
        onMouse?.Invoke(position);
    }

    public void OnHotbar1(InputAction.CallbackContext context)
    {
        OnHotbar(context, 0);
    }

    public void OnHotbar2(InputAction.CallbackContext context)
    {
        OnHotbar(context, 1);
    }

    public void OnHotbar3(InputAction.CallbackContext context)
    {
        OnHotbar(context, 2);
    }

    public void OnHotbar4(InputAction.CallbackContext context)
    {
        OnHotbar(context, 3);
    }

    public void OnSkill1(InputAction.CallbackContext context)
    {
        OnSkill(context, 0);
    }

    public void OnSkill2(InputAction.CallbackContext context)
    {
        OnSkill(context, 1);
    }

    public void OnSkill3(InputAction.CallbackContext context)
    {
        OnSkill(context, 2);
    }

    public void OnSkill4(InputAction.CallbackContext context)
    {
        OnSkill(context, 3);
    }

    public void OnLeftMouse(InputAction.CallbackContext context)
    {
        if (IsClicked(context)) onMouseDown?.Invoke();
        else if (context.canceled) onMouseUp?.Invoke();
    }

    public void OnUseConsumable(InputAction.CallbackContext context)
    {
        if (!IsClicked(context)) return;
        onUseConsumable?.Invoke();
    }
}
