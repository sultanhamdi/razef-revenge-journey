# Over-the-Shoulder Camera Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Replace the tilted top-down camera with a Skyrim-style over-the-shoulder orbit camera: the player always faces the camera yaw, moves camera-relative and attacks toward a centre crosshair.

**Architecture:** Pure math lives in a new static `CameraMath` (tested in EditMode). `CameraFollow` keeps its name and GameManager-facing API (`target`, `zoom`, `SnapToTarget()`) but becomes an orbit rig: it reads `Player/Look` in `Update` (runs before `PlayerController`) and places itself in `LateUpdate` with a sphere-cast against walls. `PlayerController` reads the camera's yaw and a centre-screen ray for `AimPoint`/`AimDirection`. `GameUI` drives cursor lock, crosshair visibility and look input from `ModalStack.PausedChanged`.

**Tech Stack:** Unity 6000.6.0f1, URP, Input System (`InputSystem.actions`), NUnit EditMode tests, code-first builders (`Assets/_Game/Editor/Builders`).

**Spec:** `docs/superpowers/specs/2026-11-17-over-the-shoulder-camera-design.md`

## Global Constraints

- The user runs all git commands. Never run `git commit`/`push`/`branch`; each task ends with a test run, and the commit commands are handed over at the end (Task 7). Branch: `fp-eas`.
- Don't edit `.cs` files while the Editor is in Play mode.
- After writing `.cs`: `AssetDatabase.Refresh()` in one `Unity_RunCommand`, then `Unity_GetConsoleLogs` (errors) in the next.
- Tests: `Unity_RunCommand` → `Razef.Editor.TestRunnerBridge.RunEditMode("<class or empty>")`, then read `Temp/razef-test-results.txt` (line 1 `RESULT: PASS n/n`). The active scene must not be dirty.
- Statics reset in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` (domain reload is off).
- Input only through `InputSystem.actions`; RunCommand snippets touching Input System types use reflection.
- Pause only through `ModalStack`; cursor follows `ModalStack.PausedChanged`, not `Time.timeScale`.
- Every player-facing string goes through `Loc` with the key in both `StringsId` and `StringsEn`; no em-dash (U+2014).
- **Never run `Razef/Build/Levels`** (it would erase the team's dressing placed directly in `Level_X.prefab`).
- Spec values (all [Asumsi], Inspector-tunable): pivot +1.6 m, shoulder 0.6 m right, arm 4.5 m × `LevelRoot.cameraZoom`, pitch −35°..60° start 15°, FOV 60°, collision sphere radius 0.25 m, padding 0.2 m, min distance 0.6 m, recover ≈0.15 s; mouse 0.1°/px, stick 180°/s yaw and 120°/s pitch at 1×; sensitivity slider 0/50/100 % → 0.25×/1×/2×, default 50 %, key `razef.lookSensitivity`; aim ray 100 m; near-aim fallback below 1.5 m (flat).

## Review Focus

1. **Menu round-trip:** open pause, close it; open MathGate, pick a card → cursor locked again, camera turns again, crosshair visible again. Owner: Task 4 (Play check step).
2. **Camera against walls:** player backed into a room corner and standing in the 3 m door corridor → camera never shows outside the room. Owner: Task 2 (Play screenshot step).
3. **Aim at the floor by the feet / at empty space:** attack goes along the camera's flat forward, never NaN. Owner: Task 1 (`AttackDirection` tests incl. NaN).
4. **Back to Main Menu / Restart from the pause menu:** main menu cursor visible and free; after Restart the cursor locks again. Owner: Task 4 (Play check step).
5. **Level 6:** with `cameraZoom` 1.25 the 4.9 m dragon fits on screen and the camera clears the central tower. Owner: Task 7 (Play check).

---

### Task 1: `CameraMath` (pure logic)

**Files:**
- Create: `Assets/_Game/Scripts/Core/CameraMath.cs`
- Create: `Assets/_Game/Tests/EditMode/CameraMathTests.cs`

**Interfaces:**
- Produces (static class `Razef.Core.CameraMath`):
  - `Vector3 CameraRelativeMove(Vector2 input, float cameraYaw)`: world XZ direction, magnitude clamped to 1.
  - `Vector3 AttackDirection(Vector3 playerPos, Vector3 aimPoint, float cameraYaw, float minDistance = 1.5f)`: flat, normalized; the flat direction to `aimPoint` unless it is closer than `minDistance` (flat) or not finite, then the camera's flat forward.
  - `float ClampPitch(float pitch, float min, float max)`
  - `float AllowedDistance(float desired, float hitDistance, bool hit, float padding = 0.2f, float min = 0.6f)`: `desired` when not hit, else `max(min, min(desired, hitDistance − padding))`.
  - `float NextDistance(float current, float allowed, float dt, float recoverTime)`: snaps in (`allowed < current` → `allowed`), eases out toward `allowed` with `Mathf.SmoothDamp`-free exponential `1 − exp(−dt / recoverTime)`; never exceeds `allowed`.
  - `float SensitivityMultiplier(float slider01)`: piecewise linear 0 → 0.25, 0.5 → 1, 1 → 2; input clamped to 0..1.

- [ ] **Step 1: Write the failing tests** (`Razef.Tests.CameraMathTests`)

```csharp
[Test] public void Move_ForwardFollowsCameraYaw() =>
    AssertVec(new Vector3(1, 0, 0), CameraMath.CameraRelativeMove(new Vector2(0, 1), 90f));
[Test] public void Move_StrafeRightAtYaw0_IsPlusX() =>
    AssertVec(new Vector3(1, 0, 0), CameraMath.CameraRelativeMove(new Vector2(1, 0), 0f));
[Test] public void Move_DiagonalIsClampedToOne() =>
    Assert.AreEqual(1f, CameraMath.CameraRelativeMove(new Vector2(1, 1), 0f).magnitude, 1e-4f);
[Test] public void Attack_PointsAtFarAimPoint() =>
    AssertVec(new Vector3(0, 0, 1), CameraMath.AttackDirection(Vector3.zero, new Vector3(0, 5, 10), 90f));
[Test] public void Attack_NearAimPoint_FallsBackToCameraForward() =>
    AssertVec(new Vector3(1, 0, 0), CameraMath.AttackDirection(Vector3.zero, new Vector3(0, 0, 1f), 90f));
[Test] public void Attack_NaNAimPoint_FallsBackToCameraForward() =>
    AssertVec(new Vector3(0, 0, 1), CameraMath.AttackDirection(Vector3.zero, new Vector3(float.NaN, 0, 5), 0f));
[Test] public void Pitch_IsClamped()
{
    Assert.AreEqual(60f, CameraMath.ClampPitch(80f, -35f, 60f));
    Assert.AreEqual(-35f, CameraMath.ClampPitch(-90f, -35f, 60f));
}
[Test] public void Distance_NoHitKeepsDesired() => Assert.AreEqual(4.5f, CameraMath.AllowedDistance(4.5f, 0f, false));
[Test] public void Distance_HitPullsInWithPadding() => Assert.AreEqual(2.8f, CameraMath.AllowedDistance(4.5f, 3f, true), 1e-4f);
[Test] public void Distance_NeverBelowMinimum() => Assert.AreEqual(0.6f, CameraMath.AllowedDistance(4.5f, 0.1f, true), 1e-4f);
[Test] public void NextDistance_SnapsIn() => Assert.AreEqual(2f, CameraMath.NextDistance(4.5f, 2f, 0.02f, 0.15f));
[Test] public void NextDistance_EasesOutWithoutOvershoot()
{
    float d = CameraMath.NextDistance(2f, 4.5f, 0.02f, 0.15f);
    Assert.Greater(d, 2f); Assert.Less(d, 4.5f);
    for (int i = 0; i < 200; i++) d = CameraMath.NextDistance(d, 4.5f, 0.02f, 0.15f);
    Assert.AreEqual(4.5f, d, 1e-3f);
}
[TestCase(0f, 0.25f)] [TestCase(0.5f, 1f)] [TestCase(1f, 2f)] [TestCase(-1f, 0.25f)] [TestCase(0.25f, 0.625f)]
public void Sensitivity_MapsSlider(float slider, float expected) =>
    Assert.AreEqual(expected, CameraMath.SensitivityMultiplier(slider), 1e-4f);
```

(`AssertVec` = component-wise `Assert.AreEqual(..., 1e-4f)`.)

- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.CameraMathTests")` → expect compile failure (`CameraMath` missing).
- [ ] **Step 3: Implement `CameraMath`** in `Assets/_Game/Scripts/Core/CameraMath.cs` with the signatures above.
- [ ] **Step 4: Run** `RunEditMode("Razef.Tests.CameraMathTests")` → `RESULT: PASS 17/17`.

---

### Task 2: Orbit camera rig (`CameraFollow`)

**Files:**
- Modify: `Assets/_Game/Scripts/Core/CameraFollow.cs` (rewrite body; keep class name, `target`, `zoom`, `SnapToTarget()`)
- Modify: `Assets/_Game/Scripts/Player/PlayerInputReader.cs` (add `Look`, `LookIsPointer`; remove `AimScreen`)
- Modify: `Assets/_Game/Editor/Builders/SceneBuilder.cs:140-152` (`AddCamera`: field of view 60, new defaults)
- Test: `Assets/_Game/Tests/EditMode/CameraMathTests.cs` (scene check)

**Interfaces:**
- Consumes: `CameraMath.ClampPitch`, `AllowedDistance`, `NextDistance` (Task 1).
- Produces:
  - `PlayerInputReader.Look : Vector2` (raw `Player/Look` value), `PlayerInputReader.LookIsPointer : bool` (the last active `Look` control is a `Pointer`/`Mouse`).
  - `CameraFollow` serialized fields (new names so old scene values `pitch=55, distance=18` are dropped): `float pivotHeight = 1.6f, shoulderOffset = 0.6f, armLength = 4.5f, minPitch = -35f, maxPitch = 60f, startPitch = 15f, collisionRadius = 0.25f, recoverTime = 0.15f, positionSmoothTime = 0.05f`; existing `Transform target`, `float zoom = 1f`.
  - `public bool lookEnabled = true;` (set by GameUI, Task 4).
  - `public static float Sensitivity = 1f;` reset to 1 at `SubsystemRegistration`.
  - `public float Yaw { get; }`, `public float Pitch { get; }`, `public void SetAngles(float yaw, float pitch)` (scripted checks).
  - `[DefaultExecutionOrder(-50)]`: `Update` applies look input to yaw/pitch and sets `transform.rotation`; `LateUpdate` places the camera.
- Behaviour: pivot = `target.position + up·pivotHeight`; desired position = pivot + rotation·(shoulderOffset, 0, −armLength·zoom); `Physics.SphereCast` from pivot toward it with mask `~Layers.Mask(Player, Enemy, Projectile)`, `QueryTriggerInteraction.Ignore`; distance via `AllowedDistance`/`NextDistance`. Look input: pointer → `Look × 0.1 × Sensitivity` degrees; stick → `Look × (180, 120) × Sensitivity × Time.unscaledDeltaTime`; mouse up = look up (pitch decreases). `SnapToTarget()`: yaw = `target.eulerAngles.y`, pitch = `startPitch`, full distance, position placed immediately.

- [ ] **Step 1: Write the failing test** `GameScene_CameraIsOverTheShoulder` in `CameraMathTests`: open `Assets/_Game/Scenes/Game.unity` read-only via `EditorSceneManager.OpenPreviewScene` (or load the scene asset and find the `CameraFollow`), assert `armLength == 4.5f`, `shoulderOffset == 0.6f`, `startPitch == 15f`, and the camera's `fieldOfView == 60f`.
- [ ] **Step 2: Run** → FAIL (fields don't exist).
- [ ] **Step 3: Implement** `PlayerInputReader.Look/LookIsPointer`, the new `CameraFollow`, and `SceneBuilder.AddCamera` defaults.
- [ ] **Step 4: Rebuild the Game scene** via `Razef/Build/Game Scene` only if the existing camera doesn't pick up the new defaults (new field names take their initializers); save the scene.
- [ ] **Step 5: Run** `RunEditMode("Razef.Tests.CameraMathTests")` → all pass.
- [ ] **Step 6: Play check (Review Focus 2):** enter Play paused, `GameManager.DebugInteractAltar` / `ChoicePanelView.DebugPick(0)` / `DebugPassDoor` into Level 1; `SetAngles` to face a corner and move the player into it with `Teleport`; `DevTools.StepFrames(30)`; `DevTools.CaptureWithUI` three shots (open room, corner, door corridor). Expected: no view of the outside of the room.

---

### Task 3: Camera-relative player (move, face, aim)

**Files:**
- Modify: `Assets/_Game/Scripts/Player/PlayerController.cs`
- Modify: `Assets/_Game/Scripts/Player/PlayerCombat.cs` (lines using `controller.AimPoint - transform.position`)
- Modify: `Assets/_Game/Scripts/Player/PlayerWeaponVisual.cs:669`
- Modify: `Assets/_Game/Scripts/Core/GameManager.cs` (`Awake`: `Player.Controller.AimCamera = cameraFollow.GetComponent<Camera>()`)
- Delete: `Assets/_Game/Scripts/Player/AimMath.cs`, `Assets/_Game/Tests/EditMode/AimMathTests.cs` (replaced by `CameraMath`)

**Interfaces:**
- Consumes: `CameraMath.CameraRelativeMove`, `CameraMath.AttackDirection` (Task 1); `PlayerController.AimCamera` (existing property).
- Produces: `PlayerController.AimDirection : Vector3` (flat, normalized; `CameraMath.AttackDirection(position, AimPoint, cameraYaw)`); `AimPoint` = centre ray `AimCamera.ViewportPointToRay(0.5, 0.5)` hit within 100 m (mask `~Layers.Mask(Player, Projectile)`, ignore triggers) or the ray point at 100 m.
- Behaviour: camera yaw = `AimCamera.transform.eulerAngles.y`; move = `CameraRelativeMove(input.Move, yaw) × MoveSpeed`; dodge direction = that move direction or `Forward`; rotation = `Quaternion.Euler(0, yaw, 0)` every frame; with no camera, fall back to world-relative move and current facing. `PlayerCombat.TryAttack(controller.AimDirection)` in `Update` and in `DelayThenFire`; `PlayerWeaponVisual` uses `AimDirection`.

- [ ] **Step 1: Delete `AimMath.cs` and `AimMathTests.cs`, refresh** → the console's compile errors list every caller to update (the direction math itself is covered by Task 1's tests; the wiring is covered by Step 4's Play check).
- [ ] **Step 2: Implement** the controller, combat and visual changes; set `AimCamera` in `GameManager.Awake`.
- [ ] **Step 3: Run** full `RunEditMode("")` → all pass (count drops by the 4 deleted `AimMathTests`).
- [ ] **Step 4: Play check (Review Focus 3):** Level 1 with Palu and with Panah (via `ChoicePanelView.DebugPick`): `SetAngles` toward a golem, `PlayerCombat.TryAttack(controller.AimDirection)`, step frames, assert the golem's HP dropped; `SetAngles(yaw, 60)` (looking at the floor), confirm `AimDirection` equals the camera's flat forward.

---

### Task 4: Cursor lock, crosshair, look gating

**Files:**
- Create: `Assets/_Game/Scripts/UI/CursorLock.cs`
- Modify: `Assets/_Game/Scripts/UI/GameUI.cs` (`Bind`)
- Modify: `Assets/_Game/Scripts/UI/HUDView.cs` (`public GameObject crosshair;`)
- Modify: `Assets/_Game/Scripts/UI/MainMenuUI.cs` (unlock on start)
- Modify: `Assets/_Game/Scripts/Player/PlayerInputReader.cs` (`AttackHeld` false while waiting for lock, WebGL player only)
- Modify: `Assets/_Game/Editor/Builders/UIBuilder.cs` (`BuildHud`: crosshair)
- Test: `Assets/_Game/Tests/EditMode/CursorLockTests.cs`, `Assets/_Game/Tests/EditMode/UIPrefabTests.cs`

**Interfaces:**
- Produces (static `Razef.UI.CursorLock`):
  - `(CursorLockMode mode, bool visible) StateFor(bool menuOpen)` → `(None, true)` when open, `(Locked, false)` otherwise.
  - `void Apply(bool menuOpen)` sets `Cursor.lockState`/`Cursor.visible` from `StateFor`.
  - `bool WaitingForLock` (WebGL player: gameplay wants a lock but `Cursor.lockState != Locked`).
- `GameUI.Bind`: `CursorLock.Apply(false)`, `hud.crosshair.SetActive(true)`; on `Modals.PausedChanged(paused)`: `CursorLock.Apply(paused)`, `hud.crosshair.SetActive(!paused)`, `gm.cameraFollow.lookEnabled = !paused` (null-checked).
- Crosshair: `UIKit.Diamond(t, hudRoot, 14f, t.brassHi)`, anchored at screen centre, `raycastTarget = false`, named `Crosshair`.

- [ ] **Step 1: Write the failing tests**

```csharp
// CursorLockTests
[Test] public void MenuOpen_FreesCursor() => Assert.AreEqual((CursorLockMode.None, true), CursorLock.StateFor(true));
[Test] public void Gameplay_LocksAndHidesCursor() => Assert.AreEqual((CursorLockMode.Locked, false), CursorLock.StateFor(false));
[Test] public void StackedModals_UnlockOnlyAfterLastCloses()
{
    var stack = new ModalStack(); var states = new List<bool>();
    stack.PausedChanged += p => states.Add(p);
    object a = new object(), b = new object();
    stack.Open(a); stack.Open(b); stack.Close(a);
    CollectionAssert.AreEqual(new[] { true }, states);
    stack.Close(b);
    CollectionAssert.AreEqual(new[] { true, false }, states);
}
// UIPrefabTests
[Test] public void Hud_HasCentredCrosshair()  // load GameUI prefab contents
{   /* hud.crosshair not null, name "Crosshair", RectTransform anchorMin == anchorMax == (0.5,0.5),
       anchoredPosition == Vector2.zero, Image.raycastTarget == false */ }
```

- [ ] **Step 2: Run** both classes → FAIL (types/fields missing).
- [ ] **Step 3: Implement** `CursorLock`, the `GameUI`/`HUDView`/`MainMenuUI`/`PlayerInputReader` changes and the crosshair in `UIBuilder.BuildHud`.
- [ ] **Step 4: Rebuild UI:** `UIBuilder.BuildGameUI(true)` (it opens its own scratch scene; don't nest it).
- [ ] **Step 5: Run** `RunEditMode("")` → all pass.
- [ ] **Step 6: Play check (Review Focus 1, 4):** in Play, read `Cursor.lockState` (expect `Locked`); `PauseMenuView.HandleEscape()` → `None` + crosshair hidden + `lookEnabled` false; escape again → `Locked`; open MathGate (`DebugKillAllEnemies`, `DebugInteractAltar`) → `None`; `DebugPick(0)` → `Locked`; pause → Restart → `Locked`; pause → Menu Utama → main menu shows `None`/visible.

---

### Task 5: Strafe animation for the player

**Files:**
- Modify: `Assets/_Game/Editor/Builders/CharacterBuilder.cs` (`Art` gets `Clip StrafeBack, StrafeLeft, StrafeRight`; player art uses `W("BattleWalkBack")`, `W("BattleWalkLeft")`, `W("BattleWalkRight")`; `Controller` builds a 2D locomotion tree when those are set)
- Modify: `Assets/_Game/Scripts/Characters/CharacterAnimator.cs` (`MoveXId`, `MoveZId`; for the player set local velocity)
- Test: `Assets/_Game/Tests/EditMode/CharacterPrefabTests.cs`

**Interfaces:**
- Produces: animator parameters `MoveX`, `MoveZ` (floats, player controller only; `Speed` stays on every controller). `CharacterAnimator.MoveXId`, `MoveZId` (`Animator.StringToHash`).
- Player locomotion tree: `BlendTreeType.SimpleDirectional2D`, children at `(0,0)` Idle01, `(0, runSpeed)` BattleRunForward, `(0, −runSpeed)` BattleWalkBack, `(−runSpeed, 0)` BattleWalkLeft, `(runSpeed, 0)` BattleWalkRight; strafe/back child `timeScale` chosen so feet don't slide at `PlayerBase.MoveSpeed` (builder's call, checked visually).
- `CharacterAnimator.Update` (player only): `local = transform.InverseTransformDirection(v)`; `SetFloat(MoveXId, local.x, 0.08f, dt)`, `SetFloat(MoveZId, local.z, 0.08f, dt)`.

- [ ] **Step 1: Write the failing tests** in `CharacterPrefabTests`:
  - `Player_LocomotionIs2DWithStrafes`: player controller has float params `MoveX`, `MoveZ`; the `Locomotion` state's motion is a `BlendTree` with `blendType == SimpleDirectional2D` and 5 children whose clip names include `BattleWalkBack`, `BattleWalkLeft`, `BattleWalkRight`.
  - `Enemies_KeepSpeedBlend` (`[TestCase]` vanguard, shooter, flanker, dragon): locomotion tree is `Simple1D` on `Speed`, no `MoveX` parameter.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.CharacterPrefabTests")` → FAIL.
- [ ] **Step 3: Implement** the builder and animator changes.
- [ ] **Step 4: Rebuild** with `PrefabBuilder.BuildPlayer(true)` inside a scratch scene (new additive empty scene, set active, build, close) so the open scene isn't dirtied. Don't rebuild enemies or levels.
- [ ] **Step 5: Run** `RunEditMode("")` → all pass.
- [ ] **Step 6: Play check:** in Play, `PlayerController.DebugDodge(player.transform.right)`, `DevTools.StepFrames(3)` → the player's Animator reports `MoveX > 0.5` and `|MoveZ| < 0.5`; `DebugDodge(-player.transform.forward)` → `MoveZ < -0.5`. Strafe foot-sliding is judged by the user in the build (Task 7 hand-off).

---

### Task 6: Settings sensitivity + How to Play text

**Files:**
- Modify: `Assets/_Game/Scripts/UI/Model/GameSettings.cs` (`KeyLookSensitivity = "razef.lookSensitivity"`, `DefaultLookSensitivity = 0.5f`, `LookSensitivity` clamped 0..1, Load/Save)
- Modify: `Assets/_Game/Scripts/UI/Kit/SettingsApplier.cs` (`Apply`: `CameraFollow.Sensitivity = CameraMath.SensitivityMultiplier(s.LookSensitivity)`)
- Modify: `Assets/_Game/Scripts/UI/Pages/SettingsView.cs` (`public MenuSliderItem lookSensitivity;` bound and wired like `sfx`)
- Modify: `Assets/_Game/Editor/Builders/UIPagesBuilder.cs` (`BuildSettings`: 9 rows; row `settings.look` after `settings.sfx`; panel height 846 → 910, column height `9 * RowHeight + 8 * 4f`)
- Modify: `Assets/_Game/Scripts/Localization/StringsId.cs`, `StringsEn.cs`
- Test: `Assets/_Game/Tests/EditMode/GameSettingsTests.cs`, `UIPagesTests.cs`

**Interfaces:**
- Consumes: `CameraFollow.Sensitivity` (Task 2), `CameraMath.SensitivityMultiplier` (Task 1).
- Strings (exact copy):
  - `settings.look`: ID `SENSITIVITAS KAMERA`, EN `CAMERA SENSITIVITY`
  - `howto.key.move`: ID `Bergerak (relatif kamera)`, EN `Move (camera-relative)`
  - `howto.key.aim`: ID `Putar kamera dan membidik`, EN `Turn camera and aim`

- [ ] **Step 1: Write the failing tests**
  - `GameSettingsTests.LookSensitivity_DefaultsToHalf`: fresh `MemorySettingsStore` → `Load()` → `0.5f`.
  - `GameSettingsTests.LookSensitivity_RoundTripsAndClamps`: set `1.7f` → reads `1f`; set `0.3f`, `Save()`, new `GameSettings` on the same store, `Load()` → `0.3f`, and the store holds key `razef.lookSensitivity`.
  - `UIPagesTests.SettingsPrefab_HasRowsInOrder`: update to 10 items; `items[7]` is `view.lookSensitivity`, `items[8]` `debugOnStart`, `items[9]` `back`.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.GameSettingsTests")` and `("Razef.Tests.UIPagesTests")` → FAIL.
- [ ] **Step 3: Implement** settings, applier, view, builder and strings.
- [ ] **Step 4: Rebuild** `UIPagesBuilder.BuildAll()` (pages are nested in `GameUI` and `MainMenuUI`, which pick it up).
- [ ] **Step 5: Run** `RunEditMode("")` → all pass; `DevTools.CapturePrefabUI("Assets/_Game/Prefabs/UI/Pages/Settings.prefab", "settings_look.png")` and `.../HowToPlay.prefab` → rows fit, nothing truncated.

---

### Task 7: Docs, full Play run, Windows build, hand-off

**Files:**
- Modify: `docs/razef-design.md` (§1 Kontrol & Kamera, §7.3 Flanker note "di luar layar", §8 crosshair + Pengaturan row, §14 Cara main, Riwayat entry 2026-11-17 with test total)
- Modify: `CLAUDE.md` (Code layout: `CameraMath`, `CameraFollow` orbit rig, `CursorLock`; Gotchas: cursor locked during play, unlocked by `ModalStack`; Play-mode checks: `CameraFollow.SetAngles`)
- Modify: `docs/superpowers/specs/2026-11-17-over-the-shoulder-camera-design.md` (status → implemented)

- [ ] **Step 1: Update docs** as listed.
- [ ] **Step 2: Full run:** `RunEditMode("")` → `RESULT: PASS n/n`.
- [ ] **Step 3: Play check (Review Focus 5):** Safe Room → Level 6 with `DebugKillAllEnemies`/`DebugInteractAltar`/`DebugPick(0)`/`DebugPassDoor`; in Level 6 `SetAngles` toward the dragon, step 200 frames, capture: dragon fully on screen, camera not inside the tower.
- [ ] **Step 4: Build** Windows (`BuildPipeline.BuildPlayer` → `Builds/Windows/RazefRevengeJourney.exe`), smoke-run 20 s, check `Player.log` for exceptions.
- [ ] **Step 5: Hand-off:** list for the user to feel in the build (mouse sensitivity, strafe animation, camera in corners), then the commands:

```bash
git restore "Assets/_Game/Art/Fonts" "Assets/TextMesh Pro" "Assets/TutorialInfo" ProjectSettings
git add Assets/_Game docs Builds/Windows
git commit -m "feat(camera): Skyrim-style over-the-shoulder camera, crosshair aim, strafe animation, sensitivity setting" -m "Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
git push -u origin fp-eas
```
