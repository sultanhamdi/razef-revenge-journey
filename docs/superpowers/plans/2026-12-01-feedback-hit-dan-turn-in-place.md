# Feedback Hit dan Turn-in-Place Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The player sees where a hit came from and how hard it was (direction diamond, red flash, camera shake, low-HP pulse), and turning the camera while standing no longer slides the feet.

**Architecture:** A `HitFeedbackView` on the GameUI canvas listens to the player's `Health.Damaged`, drives pooled direction diamonds and a red vignette, and calls `CameraFollow.Shake`. A `TurnInPlace` component on the player's Model lets the model's yaw lag the camera-facing root while idle and catch up with a side-step; `AimLook` already twists the chest back to the crosshair. Pure math in `HitFeedbackMath` and `TurnInPlace.Step`.

**Tech Stack:** Unity 6000.6.10f1, C#, uGUI, Mecanim, NUnit EditMode tests via `TestRunnerBridge`, Unity MCP Play-mode checks.

**Spec:** `docs/superpowers/specs/2026-12-01-feedback-hit-dan-turn-in-place-design.md`

## Global Constraints

- Feedback only for damage > 0; all timers on scaled time (frozen while paused).
- Indicator: theme `diamond` sprite, ring radius 70 px, fade 0.8 s, 4 slots, same slot for sources within ±20°. Flash alpha `clamp01(dealt / (MaxHP × 0.2)) × 0.6`, fade 0.4 s. Low HP < 30 %: pulse ±1 Hz between alpha 0.15 and 0.3. Shake 0.05–0.15 m over 0.2 s, linear decay, applied after the wall cast.
- Turn: idle = horizontal speed < 0.5 m/s, grounded, not dodging; catch up past 60° at 300°/s until < 5°; clamp 120°; moving/air/dodge returns at 720°/s; side-step MoveX ±0.6, MoveRate 0.6; Teleport/death reset.
- Builders own generated assets (GameUI via `UIBuilder.BuildGameUI(true)`, player via `PrefabBuilder.BuildPlayer(true)` in a temporary additive scene). No player build. No `.cs` edits in Play mode. User runs git. No em-dash in in-game text (no new text here).

## Review Focus

- Damage while the camera is looking down or up steeply: the indicator must still use the flat yaw (Task 1 test `ScreenAngle_IgnoresPitchAndHeight`).
- Damage whose source is the player's own position (e.g. AoE centred on the player): no indicator, flash and shake still play (Task 1 test `ScreenAngle_SourceOnThePlayer_IsNull`).
- Spinning the camera 180° in one frame while idle: offset clamps at 120°, no unbounded twist (Task 2 test `Step_ClampsTheOffset`).
- Starting to move mid catch-up: catch-up ends and the offset returns quickly (Task 2 test `Step_MovingReturnsToZero`).
- Pause during a flash or shake: nothing advances (scaled time; Task 1 Play-mode check with timeScale 0).

---

### Task 1: Hit feedback

**Files:**
- Create: `Assets/_Game/Scripts/UI/HitFeedbackMath.cs`, `Assets/_Game/Scripts/UI/HitFeedbackView.cs`
- Modify: `Assets/_Game/Scripts/Core/CameraFollow.cs` (`Shake`), `Assets/_Game/Scripts/UI/GameUI.cs` (field `hitFeedback`, bind), `Assets/_Game/Editor/Builders/UIBuilder.cs` (build it before the HUD)
- Test: `Assets/_Game/Tests/EditMode/HitFeedbackTests.cs`

**Interfaces:**
- Produces:
  - `static class HitFeedbackMath` (namespace `Razef.UI`):
    - `float? ScreenAngle(Vector3 player, Vector3 source, float cameraYaw)` — degrees clockwise from screen-up, 0 = in front, 90 = right, 180 = behind; null when flat distance < 0.1 m;
    - `float Intensity(float dealt, float maxHp)` = `clamp01(dealt / (maxHp * 0.2))`;
    - `float LowHpAlpha(float hpFraction, float time)` — 0 at ≥ 0.3, else 0.15..0.3 pulsing at 1 Hz;
    - `int SlotFor(float angle, float[] slotAngles, float[] slotLife)` — slot within ±20° that is still alive, else the oldest.
  - `CameraFollow.Shake(float amplitude, float duration)`; `CameraFollow.ShakeOffset` (current offset, scripted checks).
  - `HitFeedbackView.Bind(GameManager gm)`; public `Image vignette`, `RectTransform[] indicators`.

- [ ] **Step 1: Write the failing tests** (`HitFeedbackTests`):
  - `ScreenAngle_FrontRightBehind`: player at origin, yaw 0 → source (0,0,5) ≈ 0; (5,0,0) ≈ 90; (0,0,−5) ≈ 180; with yaw 90, source (5,0,0) ≈ 0.
  - `ScreenAngle_IgnoresPitchAndHeight`: source (5,3,0) ≈ 90.
  - `ScreenAngle_SourceOnThePlayer_IsNull`: source (0.05,1,0) → null.
  - `Intensity_ScalesWithDamage`: (10,100) = 0.5; (30,100) = 1; (0,100) = 0.
  - `LowHp_PulsesBelow30Percent`: LowHpAlpha(0.5, t) = 0 for any t; LowHpAlpha(0.2, t) between 0.15 and 0.3 for t in 0..1, and not constant.
  - `Slot_ReusesNearbyDirection`: slots at {10, 200, 0, 0} with life {0.5, 0.5, 0, 0} → SlotFor(25) = 0; SlotFor(90) = 2 (a dead slot).
  - `GameUI_HasHitFeedback`: the GameUI prefab's `GameUI.hitFeedback` is set, has a vignette Image with `vignetteRed` and 4 indicators.
- [ ] **Step 2: Run** `RunEditMode("Razef.Tests.HitFeedbackTests")` → FAIL (types missing).
- [ ] **Step 3: Implement** the math; `CameraFollow.Shake` (store amplitude/duration/time left; in `Place`, after the position is computed, add `Random.insideUnitSphere * amp * (left / duration)` using scaled `Time.deltaTime`; never while `left <= 0`); `HitFeedbackView` (subscribe in `Bind`, unsubscribe in `OnDestroy`; on `Damaged(info, dealt)` with dealt > 0: flash, slot indicator, `Shake(Mathf.Lerp(0.05f, 0.15f, intensity), 0.2f)`; `Update` fades with scaled time and applies the low-HP pulse; hidden after death); builder places a full-screen non-raycast vignette and 4 diamond indicators (22×40 px, red) under a centred ring container, before the HUD so the HUD draws on top; `GameUI.Bind` calls `hitFeedback.Bind(gm)`. Rebuild with `UIBuilder.BuildGameUI(true)`.
- [ ] **Step 4: Run** the class → PASS; full suite → PASS.
- [ ] **Step 5: Play-mode check:** apply 10 damage from in front, right and behind (`Health.ApplyDamage` with `SourcePosition`), capture with `DevTools.CaptureWithUI`: indicator top/right/bottom, vignette visible, `cameraFollow.ShakeOffset` non-zero then zero after 0.2 s; set HP to 20 % → pulse; set timeScale 0 → nothing changes over 10 frames. Stop Play.

### Task 2: Turn-in-place

**Files:**
- Create: `Assets/_Game/Scripts/Characters/TurnInPlace.cs`
- Modify: `Assets/_Game/Editor/Builders/PrefabBuilder.cs` (add `TurnInPlace` to the player's Model, next to `AimLook`)
- Generated: `Assets/_Game/Prefabs/Player/Player.prefab`
- Test: `Assets/_Game/Tests/EditMode/TurnInPlaceTests.cs`

**Interfaces:**
- Consumes: `PlayerController.IsGrounded`, `IsDodging`, CharacterController velocity; `CharacterAnimator.MoveXId`, `MoveZId`, `MoveRateId`.
- Produces: `struct TurnState { public float Offset; public bool Turning; }`; `static TurnState TurnInPlace.Step(TurnState s, float rootYawDelta, bool idle, float dt)`; constants `StartAngle = 60f, StopAngle = 5f, TurnSpeed = 300f, ReturnSpeed = 720f, MaxOffset = 120f`; `float Offset` (scripted checks).

- [ ] **Step 1: Write the failing tests** (`TurnInPlaceTests`):
  - `Step_IdleHoldsTheFeet`: from offset 0, idle, root turns +30 → offset −30, not turning.
  - `Step_CatchesUpPast60`: offset −50, root +20 → offset passes −60 → Turning true and offset moves toward 0 by 300·dt; continues until |offset| < 5 then Turning false.
  - `Step_ClampsTheOffset`: idle, root +200 in one step → |offset| ≤ 120.
  - `Step_MovingReturnsToZero`: offset −80 turning, idle false, dt 0.05 → offset −44 (720·0.05 = 36 back), Turning false.
  - `Player_HasTurnInPlace`: the player prefab's Model has `TurnInPlace`.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** `TurnInPlace` (`[DefaultExecutionOrder(50)]`, after `CharacterAnimator`): track the root's yaw delta each `Update`, `Step`, set `transform.localRotation = Euler(0, Offset, 0)`; while `Turning`, override `MoveX = −sign(Offset)·0.6`, `MoveZ = 0`, `MoveRate = 0.6` on the Animator; reset on death (`Health.IsDead`) and when the root jumps > 90° between frames with a position jump > 1 m (teleport). Rebuild the player prefab.
- [ ] **Step 4: Run** → PASS; full suite → PASS.
- [ ] **Step 5: Play-mode check:** idle, turn the camera 30° → model yaw unchanged; turn to 90° → catch-up starts, ends within 0.5 s with model facing the camera; foot slide during catch-up measured with the feet tracker (planted drift < 1 m/s); start moving mid catch-up → offset back to 0 within 0.2 s; screenshots. Stop Play.

### Task 3: Docs

- [ ] `docs/razef-design.md`: §1 (feedback hit, turn-in-place) and history; `CLAUDE.md` (local) one line each. Full suite → PASS.
