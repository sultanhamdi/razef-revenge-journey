# Loncat (Space) dan Dodge (Shift) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Space makes the player jump (real gravity, lands on any collider) so a future trap maze can be hopped; dodge moves to Shift and plays a short hop with the wizard's jump pose instead of sliding.

**Architecture:** `PlayerController` swaps its fixed floor height for a vertical speed with gravity and `CharacterController.isGrounded`, exposes `IsGrounded`/`AirTime`/`VerticalSpeed` and `Jumped`/`Landed`/`FellOut` events; pure math lives in a new `JumpMath`. The player's Animator (built by `CharacterBuilder`) gains `Airborne`/`Land`/`Dodge` states driven by `CharacterAnimator`. Traps and footsteps read `IsGrounded`.

**Tech Stack:** Unity 6000.6.0f1, C#, Input System (`Assets/InputSystem_Actions.inputactions`), Mecanim humanoid, NUnit EditMode tests via `Razef.Editor.TestRunnerBridge`, Unity MCP for Play-mode checks.

**Spec:** `docs/superpowers/specs/2026-11-19-loncat-dan-dodge-design.md`

## Global Constraints

- Jump: apex **1.0 m**, gravity **19 m/s²**, coyote time **0.1 s**, jump buffer **0.1 s**, no double jump, no jump while dodging, full WASD air control at Move Speed.
- Dodge numbers unchanged: **4 m in 0.2 s**, invulnerable, cooldown **1 s**, ground only; small hop that lands about when the dash ends.
- Fall safety net: more than **8 m** below the last safe ground → back to it, no damage, `FellOut` event.
- Keys: keyboard **Shift** (left and right) = Dodge, **Space** = Jump; gamepad **A** (`buttonSouth`) = Jump, **B** (`buttonEast`) = Dodge.
- Every player-facing string goes through `Loc` with the key in **both** `StringsId` and `StringsEn`; no em-dash (U+2014).
- Builders own generated assets: change `CharacterBuilder`/`UIPagesBuilder`, then rebuild (player prefab inside a temporary additive scene; never `Razef/Build/Levels`).
- Never edit `.cs` while the Editor is in Play mode; end every Play-mode check by stopping Play.
- No player build (Windows/WebGL) without the user's approval. The user runs all git commands.
- Update `docs/razef-design.md` (Indonesian) in the same change.

## Review Focus

- **Walking off a floor seam or small step** must not flash the jump animation or make a trap miss for long: the airborne animation needs ~0.1 s of air or upward speed (Task 3 test `ShowAirborne_IgnoresAOneFrameStep`).
- **A low ceiling** (the FP dungeon will get closed ceilings): hitting it must stop the rise at once, not glue the player to it (Task 2 Play-mode check with a temporary ceiling collider).
- **Passing a door / teleporting mid-air** must not carry the fall speed or the old safe position into the next room (Task 2 Play-mode check: `Teleport` while rising).
- **Dodge pressed in the air** is ignored, not stored until landing (Task 2 test `ShouldDodge_OnlyOnTheGround`).
- **Space while a menu is open** must not jump when the menu closes: `PlayerController.Update` returns at `timeScale 0`, and Space stays off `UI/Submit` (Task 1 test `Submit_IsNotSpace` kept).

---

### Task 1: Key bindings (Shift dodge, Space jump)

**Files:**
- Modify: `Assets/InputSystem_Actions.inputactions` (Player map: `Dodge` bindings; `Jump` already bound to `<Keyboard>/space` and `<Gamepad>/buttonSouth`)
- Modify: `Assets/_Game/Scripts/Player/PlayerInputReader.cs`
- Test: `Assets/_Game/Tests/EditMode/InputBindingsTests.cs`

**Interfaces:**
- Produces: `PlayerInputReader.JumpPressed` (`bool`, `Player/Jump` `WasPressedThisFrame`); `DodgePressed` unchanged.

- [ ] **Step 1: Write the failing tests** in `InputBindingsTests`:
  - `Dodge_IsShiftAndB`: `Player/Dodge` has bindings `<Keyboard>/leftShift`, `<Keyboard>/rightShift`, `<Gamepad>/buttonEast`, and none to `<Keyboard>/space`.
  - `Jump_IsSpaceAndA`: `Player/Jump` is a `Button` with `<Keyboard>/space` and `<Gamepad>/buttonSouth`.
  - Keep `Submit_IsNotSpace`; change its message to "Space jumps; it must not pick a card".
- [ ] **Step 2: Run** `Razef.Editor.TestRunnerBridge.RunEditMode("Razef.Tests.InputBindingsTests")`, read `Temp/razef-test-results.txt` → FAIL on the two new tests.
- [ ] **Step 3: Rebind** in the `.inputactions` JSON: replace the Dodge `<Keyboard>/space` binding with `<Keyboard>/leftShift` and add `<Keyboard>/rightShift` (groups `Keyboard&Mouse`) and `<Gamepad>/buttonEast` (groups `Gamepad`), each with a new GUID. Add `JumpPressed` to `PlayerInputReader` (`jump = actions.FindAction("Player/Jump", true)`).
- [ ] **Step 4: Run** the class again → PASS.

### Task 2: Gravity, jump and ground-only dodge in `PlayerController`

**Files:**
- Create: `Assets/_Game/Scripts/Player/JumpMath.cs`
- Modify: `Assets/_Game/Scripts/Player/PlayerController.cs`
- Test: `Assets/_Game/Tests/EditMode/JumpMathTests.cs`

**Interfaces:**
- Consumes: `PlayerInputReader.JumpPressed` (Task 1).
- Produces (all on `PlayerController` unless noted):
  - `public const float JumpHeight = 1f, Gravity = 19f, CoyoteTime = 0.1f, JumpBufferTime = 0.1f, FallOutDepth = 8f;`
  - `public bool IsGrounded { get; }` (last `Move` touched ground), `public bool IsAirborne => !IsGrounded`
  - `public float AirTime { get; }` (seconds since last grounded, 0 on the ground), `public float VerticalSpeed { get; }`
  - `public event System.Action Jumped, Landed, FellOut;`
  - `public void DebugJump()` (presses Jump once in scripted checks, like `DebugHoldMove`)
  - `static class JumpMath` (namespace `Razef.Player`): `float TakeOffSpeed(float height, float gravity)`, `float AirTime(float height, float gravity)`, `bool ShouldJump(float sinceGrounded, float sincePressed, bool dodging)`, `bool ShouldDodge(bool pressed, bool grounded, float cooldownLeft)`, `float DodgeHopSpeed(float gravity, float duration)` (lands when the dash ends: `gravity * duration / 2`).

- [ ] **Step 1: Write the failing tests** in `JumpMathTests`:
  - `TakeOff_ReachesTheApex`: `TakeOffSpeed(1f, 19f)` ≈ 6.164 (±1e-3); `AirTime(1f, 19f)` ≈ 0.649 (±1e-3).
  - `Jump_AllowsCoyoteAndBuffer`: `ShouldJump(0.05f, 0.05f, false)` true; `ShouldJump(0.15f, 0f, false)` false (too long off the ground); `ShouldJump(0f, 0.15f, false)` false (pressed too early); `ShouldJump(0f, 0f, true)` false (dodging).
  - `ShouldDodge_OnlyOnTheGround`: true only for `(true, true, 0f)`; false for `(true, false, 0f)` and `(true, true, 0.5f)` and `(false, true, 0f)`.
  - `DodgeHop_LandsWhenTheDashEnds`: `DodgeHopSpeed(19f, 0.2f)` = 1.9; its air time `2 * 1.9 / 19` = 0.2.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.JumpMathTests")` → FAIL (type missing).
- [ ] **Step 3: Implement `JumpMath`** with the signatures above (constants stay in `PlayerController`; `ShouldJump` uses `PlayerController.CoyoteTime`/`JumpBufferTime`).
- [ ] **Step 4: Rework `PlayerController.Update`.** Replace `groundY` with `verticalSpeed`:
  - track `sinceGrounded` and `sincePressed` (reset on `JumpPressed` or `DebugJump`);
  - when `ShouldJump`, set `verticalSpeed = TakeOffSpeed`, consume both timers and raise `Jumped`;
  - dodge starts only through `ShouldDodge`, and also sets `verticalSpeed = DodgeHopSpeed(Gravity, DodgeDuration)`;
  - otherwise apply gravity; on the ground hold `verticalSpeed = -2f` (sticks down small steps);
  - `motion.y = verticalSpeed * dt`; after `controller.Move`, read `collisionFlags`:
    - `Below` → grounded, and raise `Landed` on the air→ground edge;
    - `Above` while rising → `verticalSpeed = 0`;
  - store the safe position every frame while grounded and not dodging; if `transform.position.y < safe.y - FallOutDepth`, `Teleport(safe, rotation)` and raise `FellOut`;
  - `Teleport` resets `verticalSpeed`, the timers and the safe position.
  - Keep `Velocity` horizontal (AI and footsteps read it).
- [ ] **Step 5: Run** `JumpMathTests` → PASS, then the full suite → all PASS.
- [ ] **Step 6: Play-mode check** (enter paused, `DevTools.StepFrames`):
  - `DebugJump()` standing → apex 1.0 ± 0.05 m, back on the floor after 0.65 ± 0.05 s;
  - running at 5 m/s → landing ≈ 3.2 m further;
  - `DebugDodge` → peak ≤ 0.15 m, `IsGrounded` again within 0.25 s;
  - a temporary `BoxCollider` 1.6 m above the player stops the rise at once;
  - `Teleport` while rising → `VerticalSpeed` ≤ 0 next frame;
  - walking off the edge of a temporary 1 m platform falls and lands.
  - Stop Play.

### Task 3: Jump, land and dodge animation

**Files:**
- Modify: `Assets/_Game/Editor/Builders/CharacterBuilder.cs` (player `Art`, `Controller`)
- Modify: `Assets/_Game/Scripts/Characters/CharacterAnimator.cs`
- Generated: `Assets/_Game/Art/Animators/AC_player.controller`, `Assets/_Game/Prefabs/Player/Player.prefab`
- Test: `Assets/_Game/Tests/EditMode/CharacterPrefabTests.cs`

**Interfaces:**
- Consumes: `PlayerController.IsGrounded`, `AirTime`, `VerticalSpeed`, `IsDodging` (Task 2).
- Produces:
  - Animator parameters `Grounded` (bool, default true), `VerticalSpeed` (float), `Dodging` (bool).
  - Base-layer states `Airborne` (1D blend on `VerticalSpeed`: `JumpAir` at −1, `JumpUp` at +1), `Land` (`JumpEnd`), `Dodge` (wizard jump pose; start with `JumpUp`, swap after the visual check).
  - `CharacterAnimator.ShowAirborne(bool grounded, float verticalSpeed, float airTime) => !grounded && (verticalSpeed > 0.1f || airTime > 0.1f)`.

- [ ] **Step 1: Write the failing tests:**
  - `Player_JumpsLandsAndDodges`:
    - the player controller has the three parameters and base-layer states `Airborne`, `Land`, `Dodge`;
    - `Locomotion` has a transition to `Airborne` on `Grounded` false;
    - `Airborne` has a transition to `Land` on `Grounded` true;
    - an Any State transition to `Dodge` on `Dodging` true;
    - `Dodge` leaves when `Dodging` is false.
  - `ShowAirborne_IgnoresAOneFrameStep`: `(false, -2f, 0.02f)` false; `(false, 6f, 0.02f)` true (just jumped); `(false, -5f, 0.15f)` true (falling); `(true, 0f, 0f)` false.
  - Extend `Enemies_KeepSpeedBlend`: no `Grounded` parameter.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.CharacterPrefabTests")` → FAIL.
- [ ] **Step 3: Implement.**
  - `Art` gets `Clip JumpUp, JumpAir, JumpEnd, DodgePose` (player only: `W("JumpUp")`, `W("JumpAir")`, `W("JumpEnd")`, `W("JumpUp")`). Build the states only when they are set (enemies unchanged).
  - Transitions:
    - `Locomotion`→`Airborne`: `Grounded` false and `Dodging` false, no exit time, 0.1 s;
    - `Airborne`→`Land`: `Grounded` true, 0.05 s;
    - `Land`→`Locomotion`: exit time 0.6, 0.15 s; plus an early exit on `Speed` > 0.5, 0.1 s;
    - Any→`Dodge`: `Dodging` true, can't transition to self, 0.05 s;
    - `Dodge`→`Locomotion`: `Dodging` false and `Grounded` true, 0.1 s;
    - `Dodge`→`Airborne`: `Dodging` false and `Grounded` false.
  - `CharacterAnimator.Update` (player only) sets `Grounded = !ShowAirborne(...)`, `VerticalSpeed = clamp(v / 5, -1, 1)`, `Dodging`.
  - Rebuild the player prefab in a temporary additive scene (`PrefabBuilder.BuildPlayer(true)`).
- [ ] **Step 4: Run** the class → PASS; full suite → PASS.
- [ ] **Step 5: Play-mode check:**
  - screenshots mid-jump (rising, falling), landing, and mid-dodge from the game camera;
  - foot slide during a dodge with the feet-tracking script from the foot-sliding fix: planted contact should be none or below 1 m/s;
  - pick the dodge pose that reads best and record it in the builder.
  - Stop Play.

### Task 4: Traps and footsteps respect the air

**Files:**
- Modify: `Assets/_Game/Scripts/PCG/DungeonTrap.cs` (teammate's file: one condition plus a pure helper)
- Modify: `Assets/_Game/Scripts/Audio/GameSounds.cs`
- Test: `Assets/_Game/Tests/EditMode/DungeonTrapTests.cs` (new)

**Interfaces:**
- Consumes: `PlayerController.IsGrounded`, `Landed` (Task 2).
- Produces: `DungeonTrap.Hits(Vector3 trap, Vector3 player, float radius, bool playerGrounded)`.

- [ ] **Step 1: Write the failing test** `DungeonTrapTests.Trap_SparesAPlayerInTheAir`: `Hits(zero, (1,0,0), 1.4f, true)` true; `Hits(zero, (1,1,0), 1.4f, false)` false; `Hits(zero, (2,0,0), 1.4f, true)` false.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement.**
  - `DungeonTrap.Update` uses `Hits` with the player's `PlayerController.IsGrounded`, cached alongside `PlayerCombat`.
  - `GameSounds`: `walking` also requires `controller.IsGrounded`; subscribe `Landed` → `GameAudio.Play(Lib.footstep)` (unsubscribe in the same place as `Dodged`).
- [ ] **Step 4: Run** → PASS.
- [ ] **Step 5: Play-mode check:** spawn a `DungeonTrap` on open floor; running through it damages the player once; jumping over it at 5 m/s causes no damage. Stop Play.

### Task 5: Cara Main page, docs

**Files:**
- Modify: `Assets/_Game/Editor/Builders/UIPagesBuilder.cs` (`Controls`, row pitch)
- Modify: `Assets/_Game/Scripts/Localization/StringsId.cs`, `StringsEn.cs`
- Generated: `Assets/_Game/Prefabs/UI/Pages/HowToPlay.prefab`
- Modify: `docs/razef-design.md`, `CLAUDE.md` (local, git-ignored)
- Test: `Assets/_Game/Tests/EditMode/UIPagesTests.cs`

**Interfaces:**
- Produces: string key `howto.key.jump` = "Loncat" (ID) / "Jump" (EN).

- [ ] **Step 1: Write the failing test:** in the existing HowToPlay text check, add "Shift" and "Loncat" to the expected strings.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.UIPagesTests")` → FAIL.
- [ ] **Step 3: Implement.**
  - `Controls`: `("Shift", null, "howto.key.dodge")` and, right after it, `("Space", null, "howto.key.jump")`;
  - the 10 rows use a 45 px pitch instead of 50, so the last row stays where it is;
  - add the strings, rebuild with `UIPagesBuilder.BuildAll()`;
  - capture with `DevTools.CapturePrefabUI(UIPagesBuilder.HowToPlayPath, "howto.png")` and check that no row overlaps.
  - Docs: in `docs/razef-design.md`, update the §1 key table (Shift dodge, Space jump), the dodge bullet, a new jump/gravity bullet with the spec numbers marked [Asumsi], the §17 animation states and a history line; in CLAUDE.md, update the input list (`Player/Jump`, Dodge = Shift).
- [ ] **Step 4: Run** the full suite → all PASS; tell the user to try it in the Game scene and hand over git commands (no build).
