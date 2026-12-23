# Decked-Out

A top-down 2D pixel-art dungeon crawler in Unity **6000.7.1f1** (URP 2D). The player picks one character before a run (only the Knight so far), clears procedurally laid-out rooms, crafts armor and potions from enemy drops, and fights with a weapon plus equipped **skill tomes**.

## Design decisions to keep
- **Single player only.** No co-op or networking.
- **One character per run,** chosen before the run starts. There's no switching mid-run.
- **Don't add room-transition types or equipment slots.** The current sets are final.
- **Skeleton and CubeMachine** are early prototypes. Keep them out of the test arena's spawn list and the tests.

## Working in this repo
- **Unity runs separately.** You usually can't compile, enter Play Mode or run tests yourself. Say plainly when code hasn't been compiled or tested.
- **Prefer background tools** over taking over the user's screen.
- **Check the current file before editing it.** The user edits files too, so re-read anything you read earlier before writing over it.
- **Asset files are text (Force Text).** `.asset`, `.prefab`, `.unity`, `.anim` and `.controller` files can be read and edited as YAML. Keep each file's `.meta` and GUID.
- **Coding rules** live in the user's skills: `unity-gamedev-functions` (methods), `unity-gamedev-architecture` (classes, references, events, enums) and `unity-gamedev-refactoring` (cross-file changes). Pixel art follows `decked-out-pixel-art`.
- **Docs:**
  - `Docs/SkillSystemTD.md` is the skill-system technical design.
  - The class diagram and enemy state machines are on the whiteboard at https://claude.ai/artifact/Vb95SSnVTqxhn1r3bHZSGC. Update it when the code it shows changes.

## Layout
| Path | What's there |
|---|---|
| `Assets/Scripts/` | All game code, in the `DeckedOut` assembly (`DeckedOut.asmdef`) |
| `Assets/Scripts/Editor/` | Editor tools (`DeckedOut.Editor`): skill animation/effect creators, room layout registrar, test arena builder, sorting layer setup |
| `Assets/Scripts/Skills/Tomes/<Element>/` | One `SkillTomeSO` subclass per skill (54 skills across Chained, Earth, Fire, Haunted, Ice, Lightning, Nature, Water, Wind) |
| `Assets/ScriptableObjects/` | Items (armor, consumables, materials, skill tomes), debuffs, projectiles, recipes (`Recipes/AllItems.asset`), room layouts |
| `Assets/Animations/` | Player skill clips and per-enemy controllers and clips |
| `Assets/Sprites/` | Items (16×16), UI (`UI/BuffIcons/`), characters, effects |
| `Assets/Tests/` | EditMode and PlayMode tests, run in the test arena scene |
| `Assets/Scenes/` | `DungeonScene2` (main game), the test arena |

## Core systems

### Combat
- **Every hit goes through `HitReceiver.ReceiveHit(AttackData)`**, for the player and enemies alike. Don't damage `Health` directly. Hitting through the receiver keeps invincibility, kill detection and on-hit effects working.
- **The player's outgoing hits are scaled in `Player.ModifyOutgoing`** by Attack or Magic, element bonuses, Damage Bonus and equipment-effect modifiers.
- **Stagger.** Breaking an enemy's stagger bar deals a bonus hit. While an enemy is staggered or stunned, the player's hits on it are multiplied by the player's Stagger Multiplier. `Stagger.TakeStagger` takes the attacker so the bonus hit can be scaled.
- **Debuffs:**
  - `DebuffManager.InflictDebuff(debuff, duration, strength, potency)` adds one stack, and stacks run as coroutines.
  - `potency` comes from the player's Disruption Affinity (`Player.PotencyOf`). Each elemental debuff scales with it in its own way through `Debuff.Disrupt`.
  - Control effects (stun, disarm, blind, infect) are separate, with `ControlChanged` events.

### Stats and elements (ScriptableObject types)
- **Stats are `StatSO` assets** in `ScriptableObjects/Enums/Stat/`, all listed in `StatRegistry.asset`. Each holds `IsPercentage` and `DefaultValue`. Code gets them from `Player.Stats` (the registry), which has a named slot for every stat code reads (`Stats.MoveSpeed`, ...). Never look one up by name.
- **Elements are `ElementSO` assets** in `ScriptableObjects/Enums/Element/`, listed in `ElementRegistry.asset`. Each holds its damage-number colour, skill-bar icon, tome scroll sprite and damage-bonus stat. A null element is an untyped hit (white numbers, no bonus).
- **To add a stat or element:** create the asset and add it to its registry (and a named slot on `StatRegistrySO` only if code needs it). Nothing is stored as a number, so order no longer matters to saved data.
- **Percentage stats** are fractions (`0.2` = +20%).
- **Attack and Magic** scale relative to the character's base values (base = ×1).
- **Turn speed** is a field on `Player` (`TurnSpeed`, with modifiers), not a stat.

### Skills
- **Each skill is a `SkillTomeSO`.** `SkillManager` plays its animation, and the clip's events call `HandleEvent(skillManager, eventName)`. Event names are `SkillEvents` constants, never string literals.
- **Helpers on `SkillTomeSO`:**
  - `Hit`, `Apply`, `SpawnObject`, `SpawnVisual`, `Fire`, `Buff` / `BuffWhile`;
  - `ShowBuff` / `HideBuff` / `ClearBuff` for the player's buff bar (each tome has a `buffIcon`).
- **Spawned objects are `SkillObject`s** from that tome's pool in `PrefabPool`:
  - they're released back to the pool, never destroyed, until the tome is unequipped;
  - on a room change, everything not following the player is released;
  - `IsSummon` objects (Synthesize, Tesla Coil, Whirlwind, Quicksand, Wildfire, Erosion, Fracture) use the `SummonDamageBonus` stat.
- **Disruption Attacks** (12 skills) derive from `DisruptionAttackSO`. Their status-based effects are multiplied by Disruption Affinity.

### Enemies (`Assets/Scripts/Enemies/`)
- **Base class:** all derive from `Enemy`, which handles targeting, stagger, stun, dying, `DealDamage(target, DamageInfo)` and the status bar. Each enemy's attack elements are `ElementSO` fields (`attackElement`, plus e.g. `projectileElement`).
- **State machine pattern:** an attack with more than one phase goes **Idle → WindingUp → Executing → Idle**. The wind-up stores the chosen attack, and its last animation event calls the execute step. A single-animation attack (Rocky Slime's Burst) goes straight from Idle.
- **Interruptions:** a stagger or stun from any state returns the enemy to Idle (`OnStaggerEnd`, `OnStunChanged`). A stun cuts off animation events, so state can't wait on them while stunned.
- **Animation hooks:** clips call enemy methods by name. Some go through `EventTrigger` (`TriggerEvent1..3` → UnityEvents set in the prefab). Check the clips before renaming a method.
- **Current enemies:** Slime, Bird, Rocky Slime, Flower Spirit, Tree Spirit, and the Slime Dryad boss (spawned by `BossSpawner`).

### World and UI
- **`DungeonGenerator`** builds the floor and loads rooms (`LoadRoom`). It also handles map fast-travel (`TeleportTo`, only between cleared rooms and out of combat).
- **Game-wide events are ScriptableObject channels** in `ScriptableObjects/Events/` (code in `Scripts/Events/`): `RoomChanged`, `InventoryUpdated`, `FocusItem` / `UnfocusItem`, `PickupItem` / `DropItem`, `MenuOpened`, `DialogueStarted`, `Kill`, plus `CombatState` (`StartCombat` / `EndCombat`, `InCombat`, Started / Ended events). There is no static `EventManager`.
  - Raisers and listeners hold the asset as a `[SerializeField]` named after it (`roomChanged` → `RoomChanged.asset`). **Tools → Decked-Out → Wire Event Channels** fills empty channel fields in every prefab and scene by that name.
  - Every `Subscribe` has a matching `Unsubscribe`: `OnEnable`/`OnDisable` normally, `Awake`/`OnDestroy` for objects that hide themselves while waiting (chests, menus, the item card).
  - Per-object C# events (`Health.Dying`, `Player.Dashed`, `HitReceiver.Received`, …) stay as events on the object.
- **`Inventory`** (on the Player prefab) has unlimited item slots in a growing list. There's no static instance: player scripts use `GetComponent`, scene UI holds a `[SerializeField]` reference. `InventoryInterface` adds slots in whole rows and wraps the grid in a scroll view (`ScrollMenu`).
- **Menus:** each menu panel is a `Menu` component with its own On Opened / On Closed events for menu-specific handling. `UIManager` only keeps one open at a time (`OpenMenu(GameObject)` / `CloseMenu()`, also called by scene buttons) and adds a `Menu` to a plain panel if it lacks one.
- **Health bars:**
  - Enemies get their bar through the `StatusBarChannel` asset (`ScriptableObjects/Events/`), which the scene's `StatusBarObjectPool` registers on. The pool hands each bar the scene's `DebuffIconObjectPool`. A bar clears its icons when it returns to the pool.
  - Bosses use `BossHealthBar` instead.

## Known debt (fix when touching the area)
- **Long signatures:** the `AttackData` constructor (10 parameters) and `SkillTomeSO.Buff` (5).
- **Static lookups left:** `MainCamera.Instance` (BossSpawner, tests), `TestArena.Instance` (tests), `Player.Current` (potency and stagger fallbacks).
- **One-time migration:** `Tools/Decked-Out/Migrate Enums To Assets` must have been run once after the enum change (it deletes `Universal/Element.cs` when done). If that file still exists, run it before saving any tome, armor, consumable, debuff or character prefab.
