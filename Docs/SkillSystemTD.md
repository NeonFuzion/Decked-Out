# Skill System — Technical Design

Nov 30, 2026 · @Derek Chang

## Overview

Every skill becomes animation-driven: pressing a skill key only starts a clip, and each keyframe in that clip advances a step counter on a new player-level `SkillManager`. Each skill is a `SkillTomeSO` subclass that holds all its data and logic, including one `switch (step)` that says what happens at each keyframe. `SkillObject` becomes a general-purpose component for spawned objects that act on their own after the cast, so only some skills use it.

**Goals**

- Timing lives in the animation: windup, hit frames and recovery are set by where keyframes sit in a clip, not by code timers.
- One shared entry point for every skill keyframe, so adding a skill never adds new animation-event methods.
- One place (`SkillManager`) for the cast state: the step counter, temporary per-cast data, and taking over player movement during dashes, roots and recoil.
- A uniform cooldown hook (`SetCooldown()`) called when every skill ends, static by default and overridden by skills with variable cooldowns.
- Cover all 54 skills in the design catalog (Ice, Earth, Wind, Fire, Lightning, Water, Nature, Chained, Haunted).

**Out of scope**

- Numeric balancing. Stats use a tier scale (`None < Low < Med < High < VeryHigh`, `Var`) and get real values later.
- Art and VFX production for each clip.
- Weapon attacks, which keep their current `WeaponAnimHandle` events for now.

## Current state

Today a skill runs entirely in the frame its key is pressed, and `HotbarManager` spends mana and starts the cooldown before the skill does anything. Nothing is animation-driven.

| Area | Today | Change |
| --- | --- | --- |
| `HotbarManager.ActivateSkill` | Checks cooldown, calls `player.ConsumeMana`, starts cooldown, then calls `SkillObject.ActivateSkill(inputPhase)`; instantiates a `SkillObject` prefab per equipped tome | Only routes input to the tome: start, recast, release. No per-tome prefab. Cost and cooldown move into the cast lifecycle |
| `SkillTomeSO` | Data only: cost, cooldown, `CombatResource`, `Element`, prefab, `AttackBaseData[]` | One subclass per skill holding all data and logic: `HandleStep`, `HandleObjectStep`, `SetCooldown`, `OnRecast`, `OnRelease`, clips, spawn prefabs |
| `SkillObject` | Abstract `Initialize` + `ActivateSkill(InputActionPhase)`, one per equipped skill | Repurposed: one general-purpose component attached to spawned objects that act on their own (zones, armor, auras, summons, waves). Holds that object's step and data |
| Skill types | 4 general-purpose objects (Projectile, AngleBlast, Lingering, Movement) + a `BarrierSkillSO` stub, with matching SOs (`range`, `TickCount`, `MaxDuration`…) | Removed |
| Hits | `AttackData` + `EventManager.OnEnemyDataAcquired` | Kept, wrapped by a `Hit()` helper |
| Animation events | `WeaponAnimHandle`, `SlimeAnimHandle`: one method per event | Skills use one parameterless `OnSkillAnimEvent()` |
| Player movement | `Player.FixedUpdate` always applies move input | Skipped while `SkillManager.movementOverridden` |
| Resources | `CombatResource` enum already has Mana, Soul, Adrenaline, but `Player` only tracks Mana | Player tracks all three |
| Elements | `Element` enum: Physical, Fire, Water, Wind, Earth, Electric, Nature, Ice | The doc's Lightning = `Electric`. Chained and Haunted have no enum value yet |

**Known issues this fixes**

- Releasing a held skill key goes through the cooldown and mana checks, so Glide's release is blocked by its own cooldown and would charge mana twice.
- `ProjectileSkillObject` hard-codes `Element.Ice` instead of reading the tome's element.

## Architecture

`SkillManager` on the player owns the cast: it starts skills, receives every keyframe, holds the step counter and temporary data, and ends skills. Skill clips play on the player's Animator, so their keyframes call `SkillManager.OnSkillAnimEvent()` directly, with no relay component.

&#91;embedded content: skill system architecture · 7 components\]

Input enters through HotbarManager and keyframes through the Animator; both meet in SkillManager, which drives the per-skill switch and hands movement back to the Player.

**Components**

| Component | Lives on | Responsibility |
| --- | --- | --- |
| `HotbarManager` | Player | Routes skill input to the equipped tome: start, recast while casting, release. Stores cooldowns per slot |
| `SkillManager` (new) | Player | Active skill, `step`, per-cast data (`sm.<name>`), movement override, start/end of every cast |
| `SkillTomeSO` subclass (one per skill) | Asset | All of the skill's data and logic: cost, cooldown, resource, element, hits, clips, spawn prefabs, the cast `switch (step)`, the spawned-object switch, cooldown rule, recast and release reactions |
| `SkillObject` (repurposed, one general-purpose class) | Spawned objects that act on their own | That object's Animator step and data; forwards its keyframes and hits to its tome. Only skills with independent spawned objects use it |
| `Player` | Player | Skips move input while movement is overridden; resources, buffs, states |

**Cast lifecycle**

```
// HotbarManager
on skill input (if off cooldown, enough resource, and SkillManager not casting):
  SkillManager.StartSkill(tome)
on skill input while that skill is casting:
  tome.OnRecast(sm)
on skill input released:
  tome.OnRelease(sm)

// SkillManager: on the player
class SkillManager:
  SkillTomeSO activeSkill
  int step
  bool movementOverridden            // Player ignores its own move input while true
  data                               // temporary per-cast values, written sm.<name>

  void StartSkill(tome):
    activeSkill = tome
    step = 0
    clear data
    SpendResource(tome.cost)
    lock other skills + attacks
    Play(tome.firstClip)

  // Every keyframe in every skill clip calls this
  void OnSkillAnimEvent():
    step += 1
    activeSkill.HandleStep(this, step)

  void OverrideMovement(on/off):
    movementOverridden = on

  void SetCooldown(tome, seconds):   // writes the tome's HotbarManager slot

  void EndSkill():                   // called by each skill's last case
    activeSkill.SetCooldown(this)
    OverrideMovement(off)
    unlock
    activeSkill = null

// SkillTomeSO: one subclass per skill, holds ALL of its data and logic.
// A shared asset: never store per-cast state on it. Use sm, or the spawned SkillObject.
abstract class SkillTomeSO : EquipmentSO:
  cost, cooldown, resource, element, hits (AttackBaseData[]), clips, spawn prefabs

  abstract void HandleStep(SkillManager sm, int step)          // the cast switch
  virtual void HandleObjectStep(SkillObject obj, int step): nothing   // spawned-object switch
  virtual void OnObjectHit(SkillObject obj, Collider2D other): nothing
  virtual void OnRecast(SkillManager sm):  nothing
  virtual void OnRelease(SkillManager sm): nothing

  // Called on every skill once it ends. Static by default;
  // skills with a variable cooldown override it.
  virtual void SetCooldown(SkillManager sm):
    sm.SetCooldown(this, cooldown)

// SkillObject: ONE general-purpose component, attached to spawned objects that act
// on their own after the cast (zones, armor, auras, summons, waves). No per-skill subclass.
class SkillObject : MonoBehaviour:
  SkillTomeSO tome
  Player owner
  int step                           // reset to 0 whenever one of its clips starts or loops
  data                               // per-object values, written <object>.<name>

  void Initialize(tome, owner)

  // Every keyframe in this object's own clips calls this
  void OnSkillAnimEvent():
    step += 1
    tome.HandleObjectStep(this, step)

  void OnTriggerEnter2D(other):
    tome.OnObjectHit(this, other)

// Player
void FixedUpdate():
  if not skillManager.movementOverridden: apply move input
```

**Cooldown**

The cooldown starts only when the skill ends, through `EndSkill()` → `tome.SetCooldown(sm)`. The cooldown value lives in `HotbarManager`, never on the shared tome asset. Skills marked `cooldown: Var` override it:

| Skill | Override |
| --- | --- |
| Vanish | `cooldown / sm.dashStrength` (stronger dashes, shorter cooldown) |
| Levitate | `f(sm.flightTime)`: longer flight, longer cooldown, up to High |
| Execute | Half the base cooldown if `sm.landed`, otherwise the base (High) |

Recycle and Defibrillate shorten other abilities' remaining cooldowns through `ReduceCooldowns(%)`, which is separate from `SetCooldown()`.

**Movement override**

While `OverrideMovement(on)` is set, the skill moves the player and `Player.FixedUpdate` ignores move input. `EndSkill()` always turns it off.

| Skill | Why |
| --- | --- |
| Comet, Charge, Rush | Dashes |
| Steamjet | Recoil push |
| Ingrain | Rooted in place |
| Glide | Skill steers; input only turns, slowly |

## Animation and step rules

A case number is a keyframe number: case 1 is the first keyframe after the skill starts, case 2 the next, and the last case always calls `EndSkill()`. Each case carries a comment saying what is happening at that moment, since keyframes have no names.

**Rules**

- **Windup** is the time before keyframe 1. The skill's `windup` tier sets where it sits; `windup: None` puts keyframe 1 on frame 0.
- **Multiple clips:** `Play()` inside a skill does not reset `step`, so the next clip's keyframes continue the count. Only `StartSkill()` resets it.
- **Loops:** a looping clip's case decides whether to continue. To repeat, it rewinds with `sm.step = <its case − 1>` so the next keyframe lands on the same case. To finish, it plays the next clip, whose keyframes continue the count.
- **Cancel, recast and release** only set a flag (`sm.cancelled`, `sm.recast`, `sm.released`). The loop reads it on its next tick. Exception: while an idle clip with no keyframes is playing (Warp's `WarpIdle`), the callback plays the next clip directly, since no tick will ever read the flag.
- **Upgrades never change tome data.** The tome is shared, so an upgrade that changes a hit uses a per-cast copy (`hit{ damage Med }`) stored in `sm` or on the spawned object, never `hit.damage = ...`.
- **Per-slot state** (charges, cooldown remaining) lives in the `HotbarManager` slot, not on the tome.
- **Idle without keyframes:** a clip with no keyframes can hold a state until input arrives (Warp loops `WarpIdle` until recast plays `WarpExit`).
- **Temporary data:** a SkillTomeSO is a shared asset and stores nothing per cast; anything kept between keyframes (targets, timers, flags) is `sm.<name>`, cleared when the next skill starts.
- **Spawned objects** that act on their own (zones, summons, armor, auras, moving waves) can outlive the cast and run during later skills. They get the general-purpose SkillObject component, which calls tome.HandleObjectStep(obj, step) on each keyframe and tome.OnObjectHit(obj, other) on trigger hits. It has its own Animator and its own `step`, which resets to 0 whenever one of their clips starts or loops. Prefabs the cast drives itself (a visual crystal, a wall the cast breaks, projectiles) need no SkillObject. Data a SkillObject needs after the cast is stored on it, not in `sm`.
- **Gameplay callbacks** (projectile hit, taking damage, dashing) stay outside the switch. They change state or `Play()` a clip.
- **Long effects that should not lock you** (Fortify, Refract, Curse) spawn an armor or aura SkillObject on the player and end the cast right away, so you can still attack and use skills. Their cooldown starts at cast.

**Worked example: Comet** (three clips, one replayed per target)

```
anim:    CometCast: step 1
anim:    CometDash: steps 2–3 (replays once per target)
anim:    CometEnd: steps 4–5

switch step:
  case 1:                        // flames ignite
    OverrideMovement(on)
    SetStaggerImmune(Self, on)
    sm.targets = Chain(from: Nearest(1), jumps: n)
    Play(CometDash)
  case 2:                        // launch
    Dash(to: sm.targets.next)
  case 3:                        // strike
    Hit(sm.targets.current, hit)
    if sm.targets remain:
      sm.step = 1                // replayed CometDash lands on case 2 again
      Play(CometDash)
    else:
      Play(CometEnd)
  case 4:                        // flames fade
    SetStaggerImmune(Self, off)
  case 5:                        // recovery done
    EndSkill()
```

**Worked example: a timed loop** (Glide)

```
case 2:                          // gliding tick, GlideLoop
  Drain(Mana, Low)
  Apply(Circle(center: Self), Slowed)
  if sm.cancelled or now >= sm.endTime: Play(GlideEnd)   // next keyframe = case 3
  else: sm.step = 1                                      // next keyframe = case 2 again
```

## Supporting systems

The step system needs a shared helper class so each case stays a few lines, plus new player and enemy features that several skills depend on.

**Helper class** (`SkillActions` / `SkillTargeting`, static)

| Helper | Built on | Notes |
| --- | --- | --- |
| `Nearest(n)`, `HighestHP()`, `Cone`, `Circle`, `Ring`, `Line`, `Chain` | `Physics2D` + enemy layer; cone check from `AngleBlastSkillObject` | Return enemy colliders |
| `Hit(targets, hit)` | `AttackData` + `EventManager.OnEnemyDataAcquired` | Reads the tome's element; returns whether it landed and damage dealt (for lifesteal) |
| `Fire(projectile, pierce, bounce)` | `Shooter` / `Projectile` | Needs pierce count, bounces with redirect (Echo), homing (Infect), impact callback |
| `Pull`, `Push` | `Movement.ApplyKnockback` | Pull reverses the direction |
| `Dash(to)` | `Movement` | Used with `OverrideMovement(on)` |
| `Spawn(thing, at)` | Instantiate | Independent objects get the SkillObject component (own Animator + step) |
| `Apply(target, debuff, duration)` | `DebuffManager.InflictDebuff` |  |
| `Buff`, `Heal`, `Shield`, `Lifesteal`, `Drain` | `Player.AddTemporaryBuff`, `Health` | See player systems |
| `ReduceCooldowns(%)` | `HotbarManager` cooldown array | Recycle, Defibrillate |

**Player systems**

| Need | Exists today | Used by |
| --- | --- | --- |
| Soul and Adrenaline on the Player + `ConsumeResource(type, amount)` + per-tick drain | `CombatResource` has all three; Player only tracks Mana | Chained, Haunted, Glide, Levitate, Curse |
| Buffs beyond `PlayerStat`: move speed, attack speed, turn time, % damage, magic/physical protection | `AddTemporaryBuff` for `PlayerStat` | Glide, Fortify, Ingrain, Whirlpool, Curse, Refract, Charge, Quicksand B, Nourish, Defibrillate |
| Shields that absorb damage | No | Nourish |
| Invincible / stagger-immune | `Health.SetInvincibility`, `Stagger.SetInvincibility` | Vanish, Rush, Warp, Comet |
| Flying (ignores melee hitboxes), Invisible (enemies stop targeting) | No | Levitate, Vanish, Warp |
| `canAttack` lock, pause regen and cooldowns | No | Warp |
| Next-attack bonus kept on the Player | No | Warp |
| Hooks: on dash, on damage taken (attacker + damage type), on damage dealt (amount) | `EquipmentEffectsManager` has parameterless `OnDash`, `OnDamageTaken`, `OnDamageDealt`, `OnKill` events; they need attacker, damage type and amount | Vanish, Refract, Reroute, Shrapnel, Fortify, lifesteal skills |
| Physical vs Magic damage type on `AttackData` | Element only | Refract, Reroute, Fracture |
| `DebuffManager` on the player | No (only on the enemy prefab) | Eruption (Vulnerable), Defibrillate (Stunned), Vanish and Warp (Invisible) |
| Charges with per-charge recharge | No | Snipe, Nourish |

**Enemy systems**

| Need | Used by |
| --- | --- |
| `isBoss` | Reroute, Infect |
| `isChargingAttack` | Ionize |
| Active buff list + clear | Siphon |
| Stunned check | Execute |
| Allegiance switch: enemy AI targets other enemies | Infect |

Infected is the largest single feature: enemy AI and damage both need to know which side each unit is on. `Being.BeingType` (Friendly / Hostile) already exists and is the starting point.

**Debuffs**

Effects split into three categories, each its own `Debuff` subclass, so elemental damage-over-time never shares code with stat changes.

| Category | Field in `hit` | What it is | Effects | Class |
| --- | --- | --- | --- | --- |
| Elemental status | `status` | Tied to an element and applied by that element's hits. Strength scales with the target's element application. Some tick damage or stagger, others lower a multiplier | Burned (Fire), Electrocuted (Lightning), Poisoned (Water), Bleed (Physical), Dampened (Water: element application), Overgrown (Nature: stagger multiplier) | `ElementalStatus` (element, effect, tick rate) |
| Stat debuff | `debuff` | Lowers stats by a % for a duration, then restores them. The enemy-side mirror of `Buff` | Slowed (move speed), Weakened (defense), DamageDown (damage dealt), MagicDefenseDown (magic defense), Crippled (healing), Vulnerable (on self: move + attack speed) | One generic `StatDebuff` (list of stat + %); each named debuff is an asset, not a class |
| Control | `control` | Changes what the target can do, not a number | Stunned, Immobilized, Disarmed (can't attack), Blinded, Infected (fights for you), Invisible (on self) | `ControlEffect`, one subclass per behaviour |

Element application and the stagger multiplier can only be changed by elemental statuses (Dampened, Overgrown). A `StatDebuff` can never target them; its stat list rejects both.

Migration: Burned, Electrocuted, Bleed, Dampened and Overgrown become `ElementalStatus` assets; Slowed, Weakened and Crippled become `StatDebuff` assets, replacing their per-debuff classes. `AttackBaseData` changes from one `DebuffData` to a list, since a hit can carry several effects (Acidify: Poisoned + Weakened; Shackle: Slowed + Disarmed). `ClearDebuffs` removes all three categories.

New effects with no class today: Poisoned (`ElementalStatus` asset); DamageDown, MagicDefenseDown, Vulnerable (`StatDebuff` assets); every control effect.

## Implementation plan

Build the core loop first and prove it on the simplest skill, then add capabilities in the order the skills need them; Infected goes last.

1. **Core:** `SkillManager`, the new `SkillTomeSO` base (`HandleStep`, `HandleObjectStep`, `OnObjectHit`, `SetCooldown`, `OnRecast`, `OnRelease`), `HotbarManager` input routing (start / recast / release, cooldown at `EndSkill`), movement override in `Player.FixedUpdate`. Port Aeroslash to prove one clip end to end.
2. **Helpers:** targeting and `Hit()`. Port the other single-clip skills that already have tome assets: Snowstorm, Belch, Icicannon, Catapult, Impale.
3. **Multi-clip, loops, spawned objects:** rewrite `SkillObject` as the general-purpose spawned-object component. Port Glide (loop + cancel), Quicksand and Whirlwind (`SkillObject` zones with their own step), Fireworks (several keyframes on one case).
4. **Player systems:** resources, buffs, shields, states, hooks, damage type. Unlocks Chained, Haunted and the support skills.
5. **Enemy systems:** new debuffs, enemy info (`isBoss`, `isChargingAttack`, buffs). Infected last.
6. **Migration cleanup:** delete the four general-purpose skill objects, their SOs and the `BarrierSkillSO` stub; remove `HotbarManager`'s per-tome `SkillObject` instantiation; turn the 11 existing tome assets (Aeroslash, Belch, Catapult, Fireworks, Flamethrower, Glide, Icicannon, Impale, Quicksand, Snowstorm, Whirlwind) into their new `SkillTomeSO` subclasses.

**Per-skill checklist** (×54)

- [ ] `SkillTomeSO` subclass with its data, `HandleStep` switch, and any `HandleObjectStep` / `OnObjectHit` / `SetCooldown` / `OnRecast` / `OnRelease` override
- [ ] Tome asset: cost, cooldown, resource, element, hits, clips, spawn prefabs
- [ ] Clips on the player Animator, one keyframe per case calling `SkillManager.OnSkillAnimEvent()`, the last on the recovery frame
- [ ] Independent spawned prefabs with the `SkillObject` component and their own clips, if any
- [ ] VFX

Flamethrower has a tome asset but no entry in the catalog; decide whether to keep it.

## Appendix: skill catalog

All 54 skills follow one spec format. `desc` is the original design description; the pseudo-code under it is what the skill's SkillTomeSO subclass implements: `switch step` is HandleStep, and `<object> switch step` is HandleObjectStep for that skill's SkillObject.

**Spec format**

```
Skill <Name>
  desc:    <description from the design doc>
  element: <Element>   type: Physical|Magic, Melee|Ranged|Support
  windup:  <Tier>      cooldown: <Tier>     cost: <Resource>(<Tier>)
  hit:     damage <Tier>, stagger <Tier>[, knockback <Tier>][, status <Elemental>(<Tier>[, duration])][, debuff <StatDebuff>(<Tier>[, duration])][, control <Control>]   // status/debuff/control may repeat
  anim:    <Clip>: steps <n>–<m>
  anim:    <Clip> (on <object>): own steps

  switch step:                 // HandleStep(sm, step) on the SkillTomeSO
    case 1:                    // what's happening at this keyframe
      ...
    case <last>:               // recovery done
      EndSkill()
  <object> switch step:         // HandleObjectStep, runs on that object's SkillObject
    case 1:  ...
  on <callback>:   ...
  override SetCooldown():  ...                 // only for cooldown: Var

  upgrade A: <upgrade description>
    ...                                        // changed/added cases only
```

**Fields**

| Field | Meaning |
| --- | --- |
| `desc` | The skill's description from the design doc |
| `element` | Ice, Earth, Wind, Fire, Lightning, Water, Nature, Chained, Haunted |
| `type` | `Physical` or `Magic`, then `Melee`, `Ranged` or `Support` (two joined with `/` when the skill is both) |
| Tiers | `None < Low < Med < High < VeryHigh`, plus `Var`. `windup: None` = instant; `cooldown: Var` = overrides `SetCooldown()` |
| `cost` | `Mana`, `Adrenaline` (Chained) or `Soul` (Haunted) |
| `hit` | Damage, stagger, knockback and effects (status, debuff, control) of one hit; named variants (`tick`, `burst`, `shard`…) when a skill has several |
| `anim` | Clip name and which step numbers its keyframes cover |

**Skill Manager calls**

| Call | Meaning |
| --- | --- |
| `sm.<name>` | Temporary per-cast value on the SkillManager |
| `sm.step = n` | Rewind so the next keyframe is step n + 1 |
| `OverrideMovement(on/off)` | Stop / restore the player's own move input |
| `EndSkill()` | Set cooldown, restore movement, unlock |

**Targeting**

| Call | Meaning |
| --- | --- |
| `Nearest(n)` | n closest enemies |
| `HighestHP()` | Enemy with highest current HP |
| `Cone(range, angle)` | Enemies in a cone in the aim direction |
| `Circle(center, radius)` | Enemies in a circle |
| `Ring(center, radius)` | Enemies in a ring around center |
| `Line(from, length, width)` | Enemies in a straight line |
| `Chain(from, jumps)` | Hops from target to next nearest enemy |

**Actions**

| Call | Meaning |
| --- | --- |
| `Play(clip)` | Play a clip; its keyframes advance `step` |
| `Hit(targets, hit)` | Deal damage/stagger/knockback and apply its effects; returns whether it landed |
| `Fire(Projectile, pierce: n, bounce: n)` | Launch a projectile in the aim direction |
| `Spawn(Thing, at: pos)` | Create a zone/object/summon/aura |
| `Apply(target, Effect(strength), duration)` | Add an elemental status, stat debuff or control effect |
| `Buff(target, Stat, amount, duration)` | Temporary stat change |
| `Heal(target, amount)` / `Shield(target, amount)` | Restore HP / add a damage shield |
| `Lifesteal(ratio)` | `Heal(Self, damageDealt * ratio)` |
| `Pull(targets, toward)` / `Push(targets, away)` | Displacement |
| `Dash(to)` | Move the player quickly |
| `Drain(resource, tier)` | Spend resource per tick |
| `SetInvincible(Self, on/off)` | I-frames |
| `SetStaggerImmune(Self, on/off)` | Ignore incoming stagger damage |
| `ClearDebuffs(target)` / `ClearBuffs(target)` | Remove all |
| `ReduceCooldowns(percent)` | Shorten every ability's remaining cooldown |
| `Break(object)` / `remove <object or buff>` | Destroy a spawned object / end a buff, effect or object early |
| `Heal(...)` return value | The overflow: healing beyond max HP |
| `damageDealt` | Damage actually dealt by the last `Hit` (after defense), used by `Lifesteal` and Shackle |

**Spawn and Fire options**

| Option | Meaning |
| --- | --- |
| `Spawn(..., at:)` / `on:` / `under:` / `above` / `attached to:` / `wrapped around:` | Where it appears; `on` / `attached to` follow that unit |
| `Spawn(..., radius:)` / `shape:` / `width:` | Size or shape of a zone |
| `Spawn(..., speed:)` | The object moves forward at that speed |
| `Spawn(..., spreads:)` | How many times a burning area spreads (Wildfire) |
| `Fire(..., speed:)` / `homing:` / `spread:` / `× n` | Projectile speed, target it steers toward, fan angle, count |

**Context values**

| Value | Meaning |
| --- | --- |
| `Self` | The player |
| `Self.HP` / `Self.Mana` / `Self.Soul` | Current resource values (`-=` / `+=` change them directly) |
| `Self.flying` / `Self.canAttack` / `Self.canMove` / `Self.nextAttackBonus` | Player state flags (see Player systems) |
| `aim` | The cursor's world position |
| `aim target` | The enemy being aimed at (exact rule open) |
| `front of Self` | A point just ahead of the player in the aim direction |
| `enemies in <object>` | Enemies overlapping that spawned object's collider |
| `sm.targets.next` / `.current` / `remain` | Walking a target list: the next target, the one just reached, whether any are left |
| `now` | Current game time |
| `duration` / `maxDuration` / `tickInterval` | Per-skill tome fields |
| `DashStrength` | The dash stat from character + armor |
| `pause` / `resume cooldowns, Mana regen, HP regen` | Stop and restart those timers (Warp) |

### Ice

```
Skill Impale
  desc:    Impale a nearby target with a large ice crystal, inflicting slowing and high stagger damage.
  element: Ice    type: Physical, Melee
  windup:  Med    cooldown: High  cost: Mana(Med)
  hit:     damage Med, stagger High, debuff Slowed
  anim:    ImpaleCast: steps 1–3

  switch step:
    case 1:                        // crystal forms
      sm.target = Nearest(1)
      Spawn(IceCrystal, at: sm.target)
    case 2:                        // crystal pierces
      Hit(sm.target, hit)
    case 3:                        // recovery done
      EndSkill()

  upgrade A: Impale targets in a ring around you.
    case 1:
      sm.targets = Ring(center: Self, radius: Med)
      foreach t in sm.targets: Spawn(IceCrystal, at: t)
    case 2:
      Hit(sm.targets, hit)

  upgrade B: Kick the target away after the attack lands, doing extra damage and knockback.
    anim: ImpaleCast: steps 1–4    // adds a kick keyframe
    case 3:                        // kick
      Hit(sm.target, kick{ damage +Low, knockback High })
    case 4:
      EndSkill()
```

```
Skill Icicannon
  desc:    Fires a large icicle in a straight line that pierces through enemies.
  element: Ice    type: Magic, Ranged
  windup:  High   cooldown: Med   cost: Mana(High)
  hit:     damage Med, stagger High
  anim:    IcicannonCast: steps 1–2

  switch step:
    case 1:                        // icicle launches
      Fire(LargeIcicle, pierce: All)
    case 2:                        // recovery done
      EndSkill()
  on projectile hit(enemy):
    Hit(enemy, hit)

  upgrade A: Inflict slowing to enemies hit.
    on projectile hit(enemy):
      Hit(enemy, hit{ debuff Slowed })        // per-hit copy, tome data unchanged
```

```
Skill Snowstorm
  desc:    A short ranged blast of ice that slows and knocks back enemies.
  element: Ice    type: Magic, Melee
  windup:  Low    cooldown: Low   cost: Mana(Low)
  hit:     damage Low, stagger Med, knockback Med, debuff Slowed
  anim:    SnowstormCast: steps 1–2

  switch step:
    case 1:                        // blast
      Hit(Cone(range: Low), hit)
    case 2:                        // recovery done
      EndSkill()

  upgrade A: Inflicts blindness to enemies in an area.
    case 1:
      Hit(Cone(range: Low), hit)
      Apply(Circle(center: Self, radius: Med), Blinded)
```

```
Skill Shrapnel
  desc:    Summon a protective wall of ice, then break it to release ice shards across a wide area.
  element: Ice    type: Physical, Ranged
  windup:  High   cooldown: High  cost: Mana(High)
  shard:   damage Med, stagger High
  anim:    ShrapnelCast: steps 1–3

  switch step:
    case 1:                        // wall rises
      sm.wall = Spawn(IceWall, at: front of Self)   // blocks incoming attacks
    case 2:                        // wall shatters
      Break(sm.wall)
      Fire(IceShard × Many, spread: Wide)
    case 3:                        // recovery done
      EndSkill()
  on shard hit(enemy):
    Hit(enemy, shard)

  upgrade A: You are able to time a parry with the ice wall, which will give a damage bonus to the fragments.
    on wall blocks an attack within ParryWindow:
      sm.parried = true
    case 2:
      Break(sm.wall)
      shards = Fire(IceShard × Many, spread: Wide)
      shards.hit = sm.parried ? shard{ damage *= ParryBonus } : shard   // copy carried by the shards
    on shard hit(enemy, shardObj):
      Hit(enemy, shardObj.hit)
```

```
Skill Glide
  desc:    Create ice around you for a few seconds that boosts your own movement speed while slowing down enemies, but increases turning time. Can be cancelled early.
  element: Ice    type: Magic, Support
  windup:  Low    cooldown: Med   cost: Mana(Med, Var)
  hit:     None
  anim:    GlideCast: step 1
  anim:    GlideLoop: step 2 (repeats)
  anim:    GlideEnd: steps 3–4

  switch step:
    case 1:                        // ice forms
      OverrideMovement(on)         // skill steers: move input only turns, slowly
      Buff(Self, MoveSpeed, High)
      Buff(Self, TurnTime, +Med)
      sm.endTime = now + duration
      Play(GlideLoop)
    case 2:                        // gliding tick
      Drain(Mana, Low)
      Apply(Circle(center: Self), Slowed)
      if sm.cancelled or now >= sm.endTime: Play(GlideEnd)
      else: sm.step = 1
    case 3:                        // ice melts
      remove Glide buffs
    case 4:                        // recovery done
      EndSkill()
  override OnRecast():
    sm.cancelled = true

  upgrade A: Deal tick damage to nearby enemies as you pass them.
    case 2:
      Drain(Mana, Low)
      Apply(Circle(center: Self), Slowed)
      Hit(Circle(center: Self, radius: Low), tick{ damage Low })
      if sm.cancelled or now >= sm.endTime: Play(GlideEnd)
      else: sm.step = 1
```

```
Skill Refract
  desc:    Form protective ice armor around you that is very resistant to magic damage, but will quickly break if receiving physical damage.
  element: Ice    type: Physical, Support
  windup:  Med    cooldown: High  cost: Mana(Med)
  hit:     None
  anim:    RefractCast: steps 1–2
  anim:    RefractBreak (on armor): own step 1

  switch step:
    case 1:                        // armor forms
      armor = Spawn(IceArmor, on: Self)                     // SkillObject
      Buff(Self, MagicProtection, High, while armor active)
      Buff(Self, PhysicalProtection, VeryLow, while armor active)
    case 2:                        // recovery done
      EndSkill()
  armor switch step:
    case 1:                        // RefractBreak: armor shatters
      remove armor
  on Self takes Physical damage while armor active:
    armor.durability -= High
    if armor.durability <= 0: armor.Play(RefractBreak)
```

### Earth

```
Skill Quicksand
  desc:    Reduce all enemy movement around you and deal steady tick damage.
  element: Earth  type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Mana(Med)
  tick:    damage Low, stagger Low, debuff Slowed
  anim:    QuicksandCast: steps 1–2
  anim:    QuicksandLoop (on zone): own step 1

  switch step:
    case 1:                        // sand spreads
      zone = Spawn(Quicksand, at: Self, radius: Med)
    case 2:                        // recovery done
      EndSkill()
  zone switch step:
    case 1:                        // tick
      Hit(enemies in zone, tick)

  upgrade A: Reduces range to a cone, but fully immobilizes enemies and deals increased damage.
    case 1:
      zone = Spawn(Quicksand, shape: Cone(range: Low))
      zone.tick = tick{ damage Med, control Immobilized }   // per-object copy, tome data unchanged
    zone case 1:
      Hit(enemies in zone, zone.tick)

  upgrade B: Gain increased mobility while the skill is active.
    case 1:
      zone = Spawn(Quicksand, at: Self, radius: Med)
      Buff(Self, MoveSpeed, Med, while zone active)
```

```
Skill Earthquake
  desc:    Create a fissure in front of you, damaging enemies in a line.
  element: Earth  type: Magic, Ranged
  windup:  High   cooldown: Med   cost: Mana(Med)
  hit:     damage Med, stagger High
  anim:    EarthquakeCast: steps 1–3

  switch step:
    case 1:                        // fissure opens
      Spawn(Fissure, at: front of Self)
    case 2:                        // fissure erupts
      Hit(Line(from: Self, length: Med), hit)
    case 3:                        // recovery done
      EndSkill()
```

```
Skill Fortify
  desc:    Create a set of temporary armor that boosts your defense, but greatly reduces movement speed. When it expires, deal area damage and stagger damage around you.
  element: Earth  type: Physical, Support
  windup:  High   cooldown: High  cost: Mana(High)
  burst:   damage Low, stagger Med
  anim:    FortifyCast: steps 1–2
  anim:    FortifyBurst (on armor): own step 1

  switch step:
    case 1:                        // armor forms
      armor = Spawn(EarthArmor, on: Self)
      Buff(Self, Defense, High, while armor active)
      Buff(Self, MoveSpeed, -High, while armor active)
    case 2:                        // recovery done
      EndSkill()
  armor switch step:
    case 1:                        // FortifyBurst: armor explodes
      Hit(Circle(center: Self, radius: Med), burst)
      remove armor
  on armor duration expires:
    armor.Play(FortifyBurst)

  upgrade A: Dealing damage increases the duration slightly. Max duration is 45 seconds.
    on Self deals damage while armor active:
      armor.duration = min(armor.duration + Low, 45s)

  upgrade B: Gain the option to cancel early. Doing this boosts the area and stagger damage.
    on skill input while armor active:
      armor.cancelledEarly = true
      armor.Play(FortifyBurst)
    armor case 1:
      b = armor.cancelledEarly ? burst{ radius *= Bonus, stagger *= Bonus } : burst   // copy, tome data unchanged
      Hit(Circle(center: Self, radius: b.radius), b)
      remove armor
```

```
Skill Catapult
  desc:    Summon a large boulder and throw it in front of you.
  element: Earth  type: Physical, Ranged
  windup:  Med    cooldown: Low   cost: Mana(Low)
  hit:     damage Med, stagger Med
  anim:    CatapultCast: steps 1–3

  switch step:
    case 1:                        // boulder rises
      Spawn(LargeBoulder, above Self)
    case 2:                        // throw
      Fire(LargeBoulder)
    case 3:                        // recovery done
      EndSkill()
  on projectile hit(enemy):
    Hit(enemy, hit)

  upgrade A: The boulder shatters on impact to deal increased area damage.
    on projectile impact(pos):
      Hit(Circle(center: pos, radius: Med), shatter{ damage Med })
```

```
Skill Belch
  desc:    Summon a stream of sand and rocks from the ground that hits a medium sized area in front of you. Enemies hit will be slowed.
  element: Earth  type: Physical, Ranged
  windup:  Med    cooldown: Med   cost: Mana(Med)
  hit:     damage Med, stagger Low, debuff Slowed(Med)
  anim:    BelchCast: steps 1–3

  switch step:
    case 1:                        // ground rumbles
      sm.area = Circle(center: front of Self, radius: Med)
      Spawn(SandRockStream, from ground at: sm.area)
    case 2:                        // stream bursts out
      Hit(sm.area, hit)
    case 3:                        // recovery done
      EndSkill()
```

```
Skill Erosion
  desc:    Create a slow moving stream of sand that covers a wide area. Enemies hit will be applied with Weakness.
  element: Earth  type: Magic, Ranged
  windup:  Low    cooldown: Med   cost: Mana(Low)
  tick:    damage Low, stagger Med, debuff Weakened(Med)
  anim:    ErosionCast: steps 1–2
  anim:    SandStreamLoop (on stream): own step 1

  switch step:
    case 1:                        // stream released
      stream = Spawn(SandStream, at: Self, width: High, speed: Low)   // moves forward
    case 2:                        // recovery done
      EndSkill()
  stream switch step:
    case 1:                        // tick
      Hit(enemies in stream, tick)
```

### Wind

```
Skill Aeroslash
  desc:    A quick slash with a blade formed by the wind, knocking enemies back.
  element: Wind   type: Physical, Melee
  windup:  Low    cooldown: Low   cost: Mana(Low)
  hit:     damage Low, stagger Low, knockback Med
  anim:    AeroslashCast: steps 1–2

  switch step:
    case 1:                        // blade connects
      Hit(Cone(range: Low), hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Whirlwind
  desc:    Conjure a tornado in front of you, pulling enemies towards the center and dealing damage over time.
  element: Wind   type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Mana(Med)
  tick:    damage Low, stagger Med
  anim:    WhirlwindCast: steps 1–2
  anim:    TornadoLoop (on tornado): own step 1

  switch step:
    case 1:                        // tornado forms
      tornado = Spawn(Tornado, at: front of Self)
    case 2:                        // recovery done
      EndSkill()
  tornado switch step:
    case 1:                        // tick
      Pull(enemies in tornado, toward: tornado.center)
      Hit(enemies in tornado, tick)
```

```
Skill Flurry
  desc:    A barrage of weak air slashes that stun enemies in place for its entire duration.
  element: Wind   type: Physical, Melee
  windup:  High   cooldown: Med   cost: Mana(Med)
  tick:    damage Low, stagger High, control Stunned
  anim:    FlurryCast: step 1
  anim:    FlurryLoop: step 2 (repeats)
  anim:    FlurryEnd: step 3

  switch step:
    case 1:                        // windup done
      sm.endTime = now + duration
      Play(FlurryLoop)
    case 2:                        // slash
      Hit(Cone(range: Low), tick)  // Stunned lasts until skill ends
      if now >= sm.endTime: Play(FlurryEnd)
      else: sm.step = 1
    case 3:                        // recovery done
      EndSkill()
```

```
Skill Vanish
  desc:    Deal area damage whenever you dash, and gain I-frames and invisibility for a very short amount of time. Cooldown and damage scale with the dashes of your character + armor: stronger dashes = stronger area damage and a shorter cooldown, and vice versa.
  element: Wind   type: Magic, Support
  windup:  None   cooldown: Var   cost: Mana(Low)
  hit:     damage Var
  anim:    VanishBurst: steps 1–3

  on Self dashes (if off cooldown and enough mana):
    SkillManager.StartSkill(Vanish)
  switch step:
    case 1:                        // burst
      sm.dashStrength = DashStrength              // character + armor
      Hit(Circle(center: Self), hit{ damage scales with sm.dashStrength })
    case 2:                        // fade out
      SetInvincible(Self, on)
      Apply(Self, Invisible, VeryShort)
    case 3:                        // fade back in, recovery done
      SetInvincible(Self, off)
      EndSkill()
  override SetCooldown():
    sm.SetCooldown(this, cooldown / sm.dashStrength)
```

```
Skill Levitate
  desc:    Gain flight, allowing you to fly above enemies and passively avoid melee attacks. Deal a small amount of area damage directly below you. Can be cancelled early to retain the ability's charge.
  element: Wind   type: Magic, Support
  windup:  High   cooldown: Var   cost: Mana(Med, Var)
  tick:    damage Low, stagger None
  anim:    LevitateCast: step 1
  anim:    LevitateLoop: step 2 (repeats)
  anim:    LevitateEnd: steps 3–4

  switch step:
    case 1:                        // lift off
      Self.flying = true           // fly over enemies, avoid melee attacks
      sm.flightTime = 0
      Play(LevitateLoop)
    case 2:                        // flying tick
      sm.flightTime += tickInterval
      Drain(Mana, Low)
      Hit(Circle(center: below Self, radius: Low), tick)
      if sm.cancelled or sm.flightTime >= maxDuration: Play(LevitateEnd)
      else: sm.step = 1
    case 3:                        // land
      Self.flying = false
    case 4:                        // recovery done
      EndSkill()
  override OnRecast():
    sm.cancelled = true
  override SetCooldown():
    sm.SetCooldown(this, f(sm.flightTime))         // longer flight = longer cooldown, up to High
```

```
Skill Steamjet
  desc:    A long ranged cone shaped blast of highly pressurized steam which blasts you back from the recoil once used. Can inflict burn on targets hit.
  element: Wind   type: Magic, Ranged
  windup:  Med    cooldown: High  cost: Mana(High)
  hit:     damage Med, stagger High, status Burned(Low, chance)
  anim:    SteamjetCast: steps 1–3

  switch step:
    case 1:                        // steam blast
      Hit(Cone(range: High), hit)
    case 2:                        // recoil
      OverrideMovement(on)
      Push(Self, away from aim, Med)
    case 3:                        // recovery done
      EndSkill()
```

### Fire

```
Skill Fireworks
  desc:    Create multiple tiny explosions focused on a medium area, dealing knockback and stagger.
  element: Fire   type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Mana(High)
  hit:     damage Low, stagger High, knockback Med
  anim:    FireworksCast: steps 1–6

  switch step:
    case 1, 2, 3, 4, 5:            // one explosion each
      pos = random point in Circle(center: aim, radius: Med)
      Hit(Circle(center: pos, radius: Low), hit)
    case 6:                        // recovery done
      EndSkill()
```

```
Skill Eruption
  desc:    Summon a powerful wave of molten slag that sweeps across a wide area. Leaves you in a vulnerable state for a short time afterwards in which your movement and attack speed is slowed.
  element: Fire   type: Physical, Ranged
  windup:  High   cooldown: High  cost: Mana(High)
  hit:     damage VeryHigh, stagger Med
  anim:    EruptionCast: steps 1–3

  switch step:
    case 1:                        // slag wave released
      Spawn(SlagWave, at: front of Self, width: High)   // SkillObject, sweeps forward
    case 2:                        // exhaustion
      Apply(Self, Vulnerable, Short)
    case 3:                        // recovery done
      EndSkill()
  override OnObjectHit(wave, enemy):
    Hit(enemy, hit)
```

```
Skill Cauterize
  desc:    Stab the closest enemies with a concentrated blade of fire, dealing lower damage but causing them to take self damage for 30 seconds.
  element: Fire   type: Physical, Melee
  windup:  Med    cooldown: Med   cost: Mana(Med)
  hit:     damage Low, stagger High, status Burned(Low, 30s)
  anim:    CauterizeCast: steps 1–2

  switch step:
    case 1:                        // stab
      Hit(Nearest(n), hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Bombard
  desc:    Summon 3 meteors that strike in a large area, targeting the enemy with the most HP. Applies a lingering burn effect for a few seconds.
  element: Fire   type: Magic, Ranged
  windup:  Med    cooldown: Low   cost: Mana(Med)
  hit:     damage Med, stagger Med, status Burned(Short)
  anim:    BombardCast: steps 1–4

  switch step:
    case 1, 2, 3:                  // one meteor called each
      Spawn(Meteor, at: HighestHP())
    case 4:                        // recovery done
      EndSkill()
  on meteor impact(pos):
    Hit(Circle(center: pos, radius: High), hit)
```

```
Skill Wildfire
  desc:    Toss a fireball in front of you, which bursts upon impact and spreads a burning area of effect. The amount of spreads and damage varies depending on your current mana.
  element: Fire   type: Magic, Ranged
  windup:  High   cooldown: Med   cost: Mana(Var)
  tick:    damage Var, stagger Var, status Burned
  anim:    WildfireCast: steps 1–2
  anim:    BurningAreaLoop (on area): own step 1

  switch step:
    case 1:                        // toss
      fireball = Fire(Fireball)
      fireball.power = Self.Mana   // scales spreads + damage
    case 2:                        // recovery done
      EndSkill()
  on projectile impact(pos):
    area = Spawn(BurningArea, at: pos, spreads: f(fireball.power))
    area.power = fireball.power
  area switch step:
    case 1:                        // tick
      Hit(enemies in area, tick * f(area.power))
```

```
Skill Comet
  desc:    Cloak yourself in flames and chain-dash between enemies rapidly, inflicting burn to each hit. Gain immunity to stagger damage while this ability is being used.
  element: Fire   type: Physical, Melee
  windup:  High   cooldown: High  cost: Mana(High)
  hit:     damage High, stagger Med, status Burned
  anim:    CometCast: step 1
  anim:    CometDash: steps 2–3 (replays once per target)
  anim:    CometEnd: steps 4–5

  switch step:
    case 1:                        // flames ignite
      OverrideMovement(on)
      SetStaggerImmune(Self, on)
      sm.targets = Chain(from: Nearest(1), jumps: n)
      Play(CometDash)
    case 2:                        // launch
      Dash(to: sm.targets.next)
    case 3:                        // strike
      Hit(sm.targets.current, hit)
      if sm.targets remain:
        sm.step = 1                // replayed CometDash lands on case 2 again
        Play(CometDash)
      else:
        Play(CometEnd)
    case 4:                        // flames fade
      SetStaggerImmune(Self, off)
    case 5:                        // recovery done
      EndSkill()
```

### Lightning

```
Skill Ionize
  desc:    Create a chaining beam of electricity that deals bonus damage to enemies charging an attack.
  element: Lightning  type: Magic, Ranged
  windup:  Low    cooldown: Med   cost: Mana(Med)
  hit:     damage Med, stagger High
  anim:    IonizeCast: steps 1–2

  switch step:
    case 1:                        // beam fires
      foreach enemy in Chain(from: aim target, jumps: n):
        if enemy.isChargingAttack: Hit(enemy, hit{ damage *= Bonus })
        else:                      Hit(enemy, hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Smite
  desc:    Strike the target with a bolt of lightning that deals very high stagger damage, and inflicts the electrocuted effect.
  element: Lightning  type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Mana(Med)
  hit:     damage Low, stagger VeryHigh, status Electrocuted
  anim:    SmiteCast: steps 1–2

  switch step:
    case 1:                        // bolt strikes
      Hit(aim target, hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Overload
  desc:    Transfer a large amount of electricity into multiple targets by striking them. Deals more damage the more mana you currently have. Inflicts the electrocuted effect.
  element: Lightning  type: Physical, Melee
  windup:  Low    cooldown: Med   cost: Mana(Med)
  hit:     damage Med, stagger High, status Electrocuted
  anim:    OverloadCast: steps 1–2

  switch step:
    case 1:                        // strike
      Hit(Nearest(n), hit{ damage *= f(Self.Mana) })
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Thunderbolt
  desc:    Launch a piercing spear of lightning, heavily staggering the first target hit and chaining damage to nearby targets.
  element: Lightning  type: Physical, Ranged
  windup:  High   cooldown: Med   cost: Mana(Med)
  first:   damage Med, stagger VeryHigh
  chain:   damage Med, stagger Med
  anim:    ThunderboltCast: steps 1–2

  switch step:
    case 1:                        // spear thrown
      Fire(LightningSpear, pierce: All)
    case 2:                        // recovery done
      EndSkill()
  on first projectile hit(enemy):
    Hit(enemy, first)
    Hit(Chain(from: enemy, jumps: n), chain)
```

```
Skill Defibrillate
  desc:    Upon activation during a stunlock, instantly end the stun animation, lose 10% of your remaining health, and gain increased movement speed for a few seconds. If used outside of a stunlock, remove all debuffs and remove 30% off the cooldown of all your abilities, losing 10% of your remaining health.
  element: Lightning  type: Magic, Support
  windup:  None   cooldown: High  cost: Mana(Med)
  hit:     None
  anim:    DefibrillateCast: steps 1–2   // can be started while Stunned

  switch step:
    case 1:                        // shock
      Self.HP -= 10% of Self.HP
      if Self has Stunned:
        remove Stunned
        Buff(Self, MoveSpeed, Med, Short)
      else:
        ClearDebuffs(Self)
        ReduceCooldowns(30%)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Reroute
  desc:    When activated, gain the ability to absorb incoming magic damage for a short window. Absorbed damage is reduced to 20% for normal enemies and 60% for bosses. Activating the ability again will release the absorbed damage as a shockwave around you for 1.3 times the original damage.
  element: Lightning  type: Magic, Support
  windup:  Low    cooldown: Med   cost: Mana(Med)
  release: damage Var, stagger High
  anim:    RerouteCast: step 1
  anim:    RerouteLoop: step 2 (repeats)
  anim:    RerouteRelease: steps 3–4

  switch step:
    case 1:                        // charge up
      sm.absorbed = 0
      sm.absorbUntil = now + Short
      Play(RerouteLoop)
    case 2:                        // holding charge
      if sm.recast or now >= sm.absorbUntil: Play(RerouteRelease)   // window end releases too, so the cast can't hang
      else: sm.step = 1
    case 3:                        // shockwave
      Hit(Circle(center: Self, radius: Med), release{ damage = sm.absorbed * 1.3 })
    case 4:                        // recovery done
      EndSkill()
  on Self takes Magic damage(dmg, attacker) while now < sm.absorbUntil:
    sm.absorbed += dmg
    dmg *= attacker.isBoss ? 60% : 20%            // portion still taken
  override OnRecast():
    sm.recast = true
```

### Water

```
Skill Tsunami
  desc:    Create a large wave in front of you, which moves forward a short distance and knocks back enemies.
  element: Water  type: Physical, Melee
  windup:  Med    cooldown: Med   cost: Mana(Low)
  hit:     damage Med, stagger Med, knockback Med
  anim:    TsunamiCast: steps 1–2

  switch step:
    case 1:                        // wave rises
      Spawn(LargeWave, at: front of Self)         // SkillObject, moves forward a short distance
    case 2:                        // recovery done
      EndSkill()
  override OnObjectHit(wave, enemy):
    Hit(enemy, hit)
```

```
Skill Cleanse
  desc:    Summon a stationary raincloud that slowly heals you and removes debuffs as long as you are near it.
  element: Water  type: Magic, Support
  windup:  Med    cooldown: Med   cost: Mana(Med)
  hit:     None
  anim:    CleanseCast: steps 1–2
  anim:    RainCloudLoop (on cloud): own step 1

  switch step:
    case 1:                        // cloud forms
      cloud = Spawn(RainCloud, at: Self)          // stationary
    case 2:                        // recovery done
      EndSkill()
  cloud switch step:
    case 1:                        // rain tick
      if Self near cloud:
        Heal(Self, Med)
        ClearDebuffs(Self)
```

```
Skill Whirlpool
  desc:    Summon a whirlpool that pulls enemies towards it while inflicting slowing and damage. Gain a small damage buff while inside it.
  element: Water  type: Magic, Ranged
  windup:  High   cooldown: High  cost: Mana(Med)
  tick:    damage Med, stagger Med, debuff Slowed
  anim:    WhirlpoolCast: steps 1–2
  anim:    WhirlpoolLoop (on whirlpool): own step 1

  switch step:
    case 1:                        // whirlpool forms
      whirlpool = Spawn(Whirlpool, at: aim)
    case 2:                        // recovery done
      EndSkill()
  whirlpool switch step:
    case 1:                        // tick
      Pull(enemies near whirlpool, toward: whirlpool.center)
      Hit(enemies in whirlpool, tick)
      if Self in whirlpool: Buff(Self, Damage, Low, 1 tick)
```

```
Skill Swamp
  desc:    Create a burst of water from underneath enemies that inflicts extra slowing and damage reduction.
  element: Water  type: Physical, Ranged
  windup:  Med    cooldown: Med   cost: Mana(High)
  hit:     damage Med, stagger High, debuff Slowed(High), debuff DamageDown
  anim:    SwampCast: steps 1–3

  switch step:
    case 1:                        // ground bubbles
      sm.targets = Circle(center: aim, radius: Med)
      foreach t in sm.targets: Spawn(WaterBurst, under: t)
    case 2:                        // water bursts up
      Hit(sm.targets, hit)
    case 3:                        // recovery done
      EndSkill()
```

```
Skill Acidify
  desc:    Blast nearby targets with a burst of polluted water. Targets hit will be afflicted with Poison and Weakness.
  element: Water  type: Magic, Melee
  windup:  Med    cooldown: Med   cost: Mana(Med)
  hit:     damage Low, stagger Med, status Poisoned(High), debuff Weakened(High)
  anim:    AcidifyCast: steps 1–2

  switch step:
    case 1:                        // burst
      Hit(Circle(center: Self, radius: Low), hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Snipe
  desc:    This ability has 3 charges, with an independent reload time of 6 seconds. Each charge shoots a fast moving water projectile that pierces through up to 3 targets.
  element: Water  type: Magic, Ranged
  windup:  None   cooldown: Low   cost: Mana(Low)
  hit:     damage Low, stagger Med
  charges: 3, each reloads independently in 6s
  anim:    SnipeCast: steps 1–2

  on skill input (if slot.charges > 0):
    slot.charges -= 1             // HotbarManager slot, not the tome
    SkillManager.StartSkill(Snipe)
  switch step:
    case 1:                        // shot
      Fire(WaterBolt, speed: High, pierce: 3)
    case 2:                        // recovery done
      EndSkill()
  on projectile hit(enemy):
    Hit(enemy, hit)
```

### Nature

```
Skill Synthesize
  desc:    Summon a forest spirit that attacks enemies and heals you when nearby. Stats scale with your own.
  element: Nature  type: Magic, Support
  windup:  Med    cooldown: High  cost: Mana(Med)
  hit:     damage Low, stagger Low
  heal:    Med (burst)
  anim:    SynthesizeCast: steps 1–2
  anim:    SpiritAttack (on spirit): own step 1
  anim:    SpiritHeal (on spirit): own step 1

  switch step:
    case 1:                        // spirit summoned
      spirit = Spawn(ForestSpirit, at: Self)      // stats scale with Self
    case 2:                        // recovery done
      EndSkill()
  spirit switch step (SpiritAttack):
    case 1:                        // spirit strikes
      Hit(spirit.target, hit)
  spirit switch step (SpiritHeal):
    case 1:                        // heal pulse
      if Self near spirit: Heal(Self, Med)
```

```
Skill Infect
  desc:    Produce spores that move toward the target. If they land, the target becomes infected and will fight for you. Against bosses, inflict blindness and damage reduction for a short time.
  element: Nature  type: Physical, Ranged/Support
  windup:  Med    cooldown: Med   cost: Mana(High)
  hit:     None
  anim:    InfectCast: steps 1–2

  switch step:
    case 1:                        // spores released
      Fire(Spores, homing: target)
    case 2:                        // recovery done
      EndSkill()
  on projectile hit(enemy):
    if enemy.isBoss:
      Apply(enemy, Blinded, Short)
      Apply(enemy, DamageDown, Short)
    else:
      Apply(enemy, Infected)                      // fights for you
```

```
Skill Ingrain
  desc:    Root yourself into the ground, healing rapidly while gaining a large defense buff, but becoming immobile for the ability's duration.
  element: Nature  type: Physical, Support
  windup:  Med    cooldown: High  cost: Mana(High)
  hit:     None
  anim:    IngrainCast: step 1
  anim:    IngrainLoop: step 2 (repeats)
  anim:    IngrainEnd: steps 3–4

  switch step:
    case 1:                        // roots dig in
      OverrideMovement(on)         // immobile
      Buff(Self, Defense, High)
      sm.endTime = now + duration
      Play(IngrainLoop)
    case 2:                        // heal tick
      Heal(Self, High)
      if now >= sm.endTime: Play(IngrainEnd)
      else: sm.step = 1
    case 3:                        // roots pull out
      remove Ingrain buffs
    case 4:                        // recovery done
      EndSkill()
```

```
Skill Nourish
  desc:    Gain 3 charges, each with a short cooldown. Using this ability consumes one charge and instantly heals you for a small amount of HP, while buffing your movement speed for a few seconds. Any excess healing is used to heal allies or gain shields.
  element: Nature  type: Magic, Support
  windup:  None   cooldown: Low   cost: Mana(Med)
  hit:     None
  charges: 3, each with its own Low cooldown
  anim:    NourishCast: steps 1–2

  on skill input (if slot.charges > 0):
    slot.charges -= 1             // HotbarManager slot, not the tome
    SkillManager.StartSkill(Nourish)
  switch step:
    case 1:                        // bloom
      overflow = Heal(Self, Low)                  // returns excess healing
      Buff(Self, MoveSpeed, Med, Short)
      if overflow > 0: Heal(allies, overflow) or Shield(Self, overflow)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Recycle
  desc:    Use up 50% of your remaining mana to reduce the cooldown of all your abilities by 50%.
  element: Nature  type: Magic, Support
  windup:  Med    cooldown: High  cost: Mana(50% of current)
  hit:     None
  anim:    RecycleCast: steps 1–2

  switch step:
    case 1:                        // energy returned
      ReduceCooldowns(50%)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Siphon
  desc:    Attach several vines to the target with the highest HP or amount of Buffs, dealing damage as lifesteal and removing their buffs.
  element: Nature  type: Physical, Support
  windup:  Med    cooldown: Med   cost: Mana(Med)
  tick:    damage Low, stagger Low
  anim:    SiphonCast: step 1
  anim:    SiphonLoop: step 2 (repeats)
  anim:    SiphonEnd: step 3

  switch step:
    case 1:                        // vines latch on
      sm.target = enemy with highest HP or most buffs
      Spawn(Vines × several, attached to: sm.target)
      sm.endTime = now + duration
      Play(SiphonLoop)
    case 2:                        // drain tick
      Hit(sm.target, tick)
      Lifesteal(Med)
      ClearBuffs(sm.target)
      if now >= sm.endTime: Play(SiphonEnd)
      else: sm.step = 1
    case 3:                        // vines retract, recovery done
      EndSkill()
```

### Chained (Adrenaline)

```
Skill Lash
  desc:    A quick, refined attack using the light attack of your class. Range and damage vary between classes, but damage and attack speed get an overall boost.
  element: Chained  type: Physical, Melee
  windup:  Low    cooldown: Low   cost: Adrenaline(Low)
  hit:     damage Var, stagger Var                // from your class's light attack
  anim:    class light attack clip (speed *= Bonus): steps 1–2

  switch step:
    case 1:                        // attack connects
      Hit(light attack range, Self.lightAttack{ damage *= Bonus })
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Barrage
  desc:    An assault of quick melee attacks that can be thrown while moving. Stuns enemies hit.
  element: Chained  type: Physical, Melee
  windup:  Med    cooldown: Med   cost: Adrenaline(Med)
  tick:    damage Med, stagger High, control Stunned
  anim:    BarrageCast: step 1
  anim:    BarrageLoop: step 2 (repeats, Self can move)
  anim:    BarrageEnd: step 3

  switch step:
    case 1:                        // windup done
      sm.endTime = now + duration
      Play(BarrageLoop)
    case 2:                        // punch
      Hit(Cone(range: Low), tick)
      if now >= sm.endTime: Play(BarrageEnd)
      else: sm.step = 1
    case 3:                        // recovery done
      EndSkill()
```

```
Skill Cripple
  desc:    A blindingly fast kick aimed at a target's vitals. Landing this attack removes the target's ability to heal for 45 seconds.
  element: Chained  type: Physical, Melee
  windup:  Med    cooldown: High  cost: Adrenaline(Med)
  hit:     damage High, stagger High, debuff Crippled(45s)
  anim:    CrippleCast: steps 1–2

  switch step:
    case 1:                        // kick lands
      Hit(Nearest(1), hit)
    case 2:                        // recovery done
      EndSkill()
```

```
Skill Charge
  desc:    After a windup, charge through a group of enemies while gaining a large defense buff for the duration of the attack.
  element: Chained  type: Physical, Melee
  windup:  High   cooldown: High  cost: Adrenaline(High)
  hit:     damage High, stagger Med
  anim:    ChargeCast: steps 1–4

  switch step:
    case 1:                        // brace
      OverrideMovement(on)
      Buff(Self, Defense, High)
    case 2:                        // charge
      Dash(to: aim, through enemies)
    case 3:                        // stop
      remove Charge buff
    case 4:                        // recovery done
      EndSkill()
  on pass through(enemy):
    Hit(enemy, hit)
```

```
Skill Rush
  desc:    Dash towards a target from up to a long distance and follow up with a quick melee attack. Gain I-frames while using this ability.
  element: Chained  type: Physical, Melee
  windup:  High   cooldown: Med   cost: Adrenaline(Med)
  hit:     damage Low, stagger Med
  anim:    RushCast: steps 1–4

  switch step:
    case 1:                        // lock on
      sm.target = aim target within High range
      OverrideMovement(on)
      SetInvincible(Self, on)
    case 2:                        // dash
      Dash(to: sm.target)
    case 3:                        // strike
      Hit(sm.target, hit)
      SetInvincible(Self, off)
    case 4:                        // recovery done
      EndSkill()
```

```
Skill Execute
  desc:    Can only be used against a fully stunned target. Deal high base damage plus 60% of their missing health. This ability's cooldown is reduced by 50% if it lands.
  element: Chained  type: Physical, Melee
  windup:  Med    cooldown: Var   cost: Adrenaline(High)
  hit:     damage High, stagger High
  anim:    ExecuteCast: steps 1–2

  on skill input (only if target has Stunned):
    SkillManager.StartSkill(Execute)
  switch step:
    case 1:                        // finishing blow
      sm.landed = Hit(target, hit{ damage += 60% of (target.MaxHP - target.HP) })
    case 2:                        // recovery done
      EndSkill()
  override SetCooldown():
    sm.SetCooldown(this, sm.landed ? cooldown * 50% : cooldown)   // base cooldown High
```

### Haunted (Soul)

```
Skill Resonance
  desc:    Channel your energy through a focused beam that increases in potency the longer you focus on an enemy.
  element: Haunted  type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Soul(Med)
  tick:    damage Low (increasing), stagger Med
  lifesteal: increasing
  anim:    ResonanceCast: step 1
  anim:    ResonanceLoop: step 2 (repeats while input held)
  anim:    ResonanceEnd: step 3

  switch step:
    case 1:                        // beam opens
      sm.focusTime = 0
      Play(ResonanceLoop)
    case 2:                        // beam tick
      sm.focusTime += tickInterval
      Hit(target, tick{ damage *= f(sm.focusTime) })
      Lifesteal(f(sm.focusTime))
      if sm.released: Play(ResonanceEnd)
      else: sm.step = 1
    case 3:                        // beam closes, recovery done
      EndSkill()
  on focus moves to a different enemy:
    sm.focusTime = 0
  override OnRelease():
    sm.released = true
```

```
Skill Fracture
  desc:    Form a randomly branching line over a long distance that deals rapid tick damage to enemies hit. Every hit decreases enemy magic defense by a small amount.
  element: Haunted  type: Magic, Ranged
  windup:  Med    cooldown: Med   cost: Soul(High)
  tick:    damage Med, stagger High
  lifesteal: Med
  anim:    FractureCast: steps 1–2
  anim:    FractureLoop (on line): own step 1 (fast)

  switch step:
    case 1:                        // line splits out
      line = Spawn(BranchingLine, from: Self, length: High)   // random branches
    case 2:                        // recovery done
      EndSkill()
  line switch step:
    case 1:                        // tick
      Hit(enemies on line, tick)
      Lifesteal(Med)
      Apply(enemies on line, MagicDefenseDown(Low, stacking))
```

```
Skill Echo
  desc:    Summon a small, fast moving sphere that pierces through enemies and bounces off walls and obstacles up to 3 times. With each bounce, it will redirect to a new target.
  element: Haunted  type: Magic, Ranged
  windup:  Low    cooldown: Low   cost: Soul(Low)
  hit:     damage Med, stagger Low
  anim:    EchoCast: steps 1–2

  switch step:
    case 1:                        // sphere released
      Fire(SmallSphere, speed: High, pierce: All, bounce: 3)
    case 2:                        // recovery done
      EndSkill()
  on projectile hit(enemy):
    Hit(enemy, hit)
  on bounce off wall or obstacle:
    redirect toward a new target
```

```
Skill Warp
  desc:    Phase into a dimension in which you become invulnerable and invisible, but unable to attack, or regenerate ability cooldowns, mana, and HP. Infinite duration. The first attack you make once you end the effect has its damage increased by 30% and its stagger increased by 70%.
  element: Haunted  type: Magic, Support
  windup:  High   cooldown: High  cost: Soul(Med)
  hit:     None
  anim:    WarpCast: step 1
  anim:    WarpIdle: no keyframes (loops until recast)
  anim:    WarpExit: steps 2–3

  switch step:
    case 1:                        // phase out (infinite duration)
      SetInvincible(Self, on); Apply(Self, Invisible)
      Self.canAttack = false
      pause cooldowns, Mana regen, HP regen
      Play(WarpIdle)
    case 2:                        // phase back in
      SetInvincible(Self, off); remove Invisible
      Self.canAttack = true
      resume cooldowns, Mana regen, HP regen
      Self.nextAttackBonus = { damage *= 1.3, stagger *= 1.7 }   // kept on Player, outlives the skill
    case 3:                        // recovery done
      EndSkill()
  override OnRecast():
    Play(WarpExit)
```

```
Skill Curse
  desc:    When activated, rapidly drain your mana and HP in exchange for a 50% damage increase. The ability will end when either your HP or Mana reaches 25%.
  element: Haunted  type: Magic, Support
  windup:  Med    cooldown: High  cost: Soul(Med, increasing)
  hit:     None
  anim:    CurseCast: steps 1–2
  anim:    CurseAuraLoop (on aura): own step 1

  switch step:
    case 1:                        // curse takes hold
      aura = Spawn(CurseAura, on: Self)           // aura, so you can attack while cursed
      Buff(Self, Damage, +50%, while aura active)
    case 2:                        // recovery done
      EndSkill()
  aura switch step:
    case 1:                        // drain tick
      Drain(Mana, High); Self.HP -= High
      if Self.HP <= 25% MaxHP or Self.Mana <= 25% MaxMana: remove aura
```

```
Skill Shackle
  desc:    Create spectral chains that wrap around the highest HP enemy, rapidly draining their health and converting it into lifesteal and soul. Slows their movement and prevents them from attacking while the move is in effect.
  element: Haunted  type: Magic, Ranged
  windup:  Med    cooldown: High  cost: Soul(High)
  tick:    damage Med, stagger High, debuff Slowed, control Disarmed
  anim:    ShackleCast: steps 1–2
  anim:    ShackleLoop (on chains): own step 1 (fast)

  switch step:
    case 1:                        // chains wrap
      chains = Spawn(SpectralChains, wrapped around: HighestHP())
    case 2:                        // recovery done
      EndSkill()
  chains switch step:
    case 1:                        // drain tick
      Hit(chains.target, tick)
      Lifesteal(Med)
      Self.Soul += damageDealt * ratio
```
