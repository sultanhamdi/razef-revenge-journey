# Tarik busur, block + stamina, kombo pedang, rasa tukar Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Bow draw-and-release, melee block with stamina, a 3-hit sword combo, and a felt weapon swap, plus the AI reach fix.

**Architecture:** Each mechanic gets a pure, EditMode-tested core (`BowShot`, `Stamina`, `BlockMath`, `SwordCombo`, `SwapPop`). Thin MonoBehaviour glue lives in `PlayerCombat`, a runtime-added `PlayerBlock`, `ArmPose`, `PlayerWeaponVisual`, `CharacterAnimator`, `HUDView` and `GameSounds`. `PlayerCombat.CurrentAttack` (windup, clip, combo step, damage/speed scale) replaces the `WindupFor` calls made by listeners, so the drawn bow (no windup) and combo hit 3 (0.18 s) reach the animator, trails and arm pose.

**Tech Stack:** Unity 6000.6.10f1, C#, NUnit EditMode, Unity MCP.

**Spec:** `docs/superpowers/specs/2026-12-11-tarik-busur-block-kombo-tukar-design.md`

## Global Constraints

- GDD base numbers stay: a full draw shoots 12 damage at 35 m/s; sword hits 1–2 deal 15 in a 90° arc with a 0.5 s cooldown.
- Every player-facing string goes through `Loc` with keys in both `StringsId` and `StringsEn`. No em-dash. This plan adds no new text.
- Builders own generated assets. Change `CharacterBuilder`, `UIBuilder` and `AudioBuilder`, then rebuild with `Razef/Build/Prefabs`, `UIBuilder.BuildGameUI(true)` and `Razef/Build/Audio`. Never run Razef/Build/Levels.
- Pause through `ModalStack` only. Timers use scaled `Time.deltaTime`.
- Reset statics in `SubsystemRegistration`, and unsubscribe events in `OnDisable`/`OnDestroy`.
- Don't edit `.cs` while the Editor is in Play mode.
- The user runs git. Hand them the commands at the end.

## Review Focus

1. Releasing the attack button during pause, a MathGate or a swap must not fire a stale arrow. Covered by `BowShot` cancel tests and `PlayerCombat` gating on `timeScale`.
2. A blocked hit from behind, or an area hit, must take full damage. Covered by `BlockMath.Blocks` tests (behind, FromArea, backstab).
3. Guard break: the hit that empties stamina lands in full, and block stays down for 1.5 s. Covered by `Stamina` tests.
4. The sword combo resets on dodge, swap, altar weapon change and cancel; hit 3 never carries over to another weapon. Covered by `SwordCombo` tests and `PlayerCombat` wiring.
5. A projectile weapon's `Reach` stays 15 so the Bait & Punish Anchor doesn't walk 200 m away. Covered by a `ComputedStats` test.

---

### Task 1: Reach fix for projectile weapons

**Files:** Modify `Scripts/Stats/ComputedStats.cs:27`. Test `Tests/EditMode/StatCalculatorTests.cs`.

- [ ] Test `Reach_ProjectileWeapons_UseTheirThreatReach`: bow and staff `Compute(...).Reach == 15f`; sword reach equals its range (2.5); hammer reach equals its AoE radius (3.5).
- [ ] Run it and watch it FAIL (bow returns 200).
- [ ] Add `public const float ProjectileThreatReach = 15f;`. `Reach` returns `ProjectileThreatReach` for `Projectile` and `MagicProjectile`, `AoERadius` for `Radial`, and `Range` otherwise.
- [ ] Run it and watch it PASS.

### Task 2: Bow draw-and-release

**Files:**
- Create `Scripts/Player/BowShot.cs` and `Tests/EditMode/BowShotTests.cs`.
- Modify `Scripts/Player/PlayerCombat.cs`, `Scripts/Player/PlayerInputReader.cs`, `Scripts/Characters/ArmPose.cs`, `Scripts/Characters/ArmPoseMath.cs` (`BowDraw.Tick`), `Scripts/Characters/CharacterAnimator.cs` and `Scripts/Player/PlayerWeaponVisual.cs`.

**Interfaces (produced):**
- `public struct AttackPlan { float Windup; int Animation; int ComboStep; float DamageScale; float SpeedScale; float KnockbackAdd; }` and `PlayerCombat.CurrentAttack` (AttackPlan), set before `AttackStarted` fires.
- `public class BowShot`:
  - `const float DrawTime = 0.6f, MinDamage = 0.2f, MinSpeed = 0.5f`;
  - `static float DamageScale(float d)` = lerp(0.2, 1, clamp01 d); `static float SpeedScale(float d)` = lerp(0.5, 1, d);
  - `bool Drawing`, `float Draw`; `void Begin()`, `void Tick(float dt)`, `float Release()` returns the draw and stops, `bool Cancel()` returns true if it was drawing.
- `PlayerCombat.IsDrawing`, `PlayerCombat.DrawFraction` (0..1), event `Action DrawStarted`.
- `PlayerInputReader.DebugHoldAttack(bool)`.

Steps:
- [ ] Tests:
  - `DamageScale(0)=0.2`, `(1)=1`, `(0.5)=0.6`; `SpeedScale(0)=0.5`, `(1)=1`.
  - `Tick(0.3)` gives Draw 0.5; `Tick(1)` clamps to 1.
  - `Release` returns the draw and resets to not drawing; `Cancel` returns true once, then false.
  - `FullDrawDps_BeatsSpam`: 12/(0.6+0.3) > 12·0.2/0.3.
- [ ] Run and FAIL (no type). Implement `BowShot`. PASS.
- [ ] In `PlayerCombat.Update`, when `Build.Weapon.heldInLeftHand`:
  - press, with cooldown 0, not dodging, not dead → `bow.Begin()` and raise `DrawStarted`;
  - held → `Tick(dt)`;
  - release → `FireBow(draw)`.
  - `FireBow` sets `CurrentAttack` (Windup 0, Animation 1, DamageScale, SpeedScale), raises `AttackStarted`, then fires at once with a stats copy: Damage × DamageScale, ProjectileSpeed × SpeedScale (use `ComputedStats.Clone()`; add it if missing). Cooldown starts at release.
  - Cancel on dodge (`OnDodged`), death, weapon change (`ApplyStats`) and `Time.timeScale == 0` (`Update` returns early when dt 0: check `Time.timeScale <= 0` to cancel).
  - Other weapons keep `TryAttack`.
- [ ] `TryAttack` fills `CurrentAttack` from `WindupFor` (combo comes in Task 5). Listeners switch from `WindupFor(...)` to `combat.CurrentAttack.Windup`/`.Animation`: `CharacterAnimator.OnPlayerAttack`, `PlayerWeaponVisual.OnAttackStarted`, `ArmPose.OnAttackStarted`.
- [ ] `BowDraw.Tick(float dt, bool aiming, float? held)`: when `held` has a value, `Draw = held` and the bow raises. `ArmPose.PoseBow` passes `combat.IsDrawing ? combat.DrawFraction : null`.
- [ ] Full suite green. Play check (Task 7).

### Task 3: Stamina and block logic

**Files:**
- Create `Scripts/Combat/Stamina.cs`, `Scripts/Combat/BlockMath.cs`, `Scripts/Player/PlayerBlock.cs`, `Tests/EditMode/StaminaTests.cs` and `Tests/EditMode/BlockMathTests.cs`.
- Modify `Scripts/Combat/Health.cs`, `Scripts/Combat/DamageInfo.cs`, `Scripts/Player/PlayerCombat.cs`, `Scripts/Player/PlayerController.cs` (move multiplier) and `Scripts/Core/GameManager.cs` (refill on level start, next to `HealPercentOfMax`).

**Interfaces (produced):**
- `Stamina`:
  - `const float Max = 100, Regen = 25, RegenDelay = 1, BreakLock = 1.5f, CostPerDamage = 1.5f`;
  - `float Current`, `bool Broken` (lock time > 0);
  - `bool TrySpend(float rawDamage)`: false → current 0 and lock 1.5 s; true → spend, delay 1 s;
  - `void Tick(float dt, bool blocking)`; `void Refill()`.
- `BlockMath`:
  - `const float HalfAngle = 60f, DamageKept = 0.3f, MoveScale = 0.5f`;
  - `static bool InFront(Vector3 pos, Vector3 forward, Vector3 source)`;
  - `static bool Blockable(DamageInfo info)` = !FromArea && !IsBackstab.
- `DamageInfo.Blocked` (bool).
- `Health.DamageFilter` (`Func<DamageInfo, DamageInfo>`), applied first in `ApplyDamage`.
- `PlayerBlock`:
  - `bool IsBlocking`, `Stamina Stamina`;
  - events `Action Blocked`, `Action GuardBroken`;
  - `CanBlock(bool held, AttackType type, bool dead, bool dodging, bool attackPending, bool broken)` (static, melee types only).

Steps:
- [ ] Tests (Stamina):
  - spend 15 → current 77.5;
  - no regen within 1 s, then 25/s;
  - no regen while blocking;
  - `TrySpend(70)` at 50 → false, current 0, `Broken` for 1.5 s, then not broken;
  - `Refill` gives 100 and clears the lock.
- [ ] Tests (BlockMath):
  - in front at 0°, 59° → true; 61°, behind → false;
  - `Blockable` false for FromArea and for backstab;
  - `CanBlock` false for bow/staff, true for sword/spear/hammer/fists, false while dodging, dead, pending or broken.
- [ ] FAIL → implement → PASS.
- [ ] Glue:
  - `PlayerCombat.Awake` adds `PlayerBlock` like `HitStop`.
  - `PlayerBlock.Update` sets `IsBlocking` from `input.AimZoomHeld` via `CanBlock`, and ticks stamina.
  - The filter: if blocking, `Blockable` and `InFront` (forward = `controller.Forward`), then `TrySpend(Amount)` → Amount × 0.3, Blocked = true, raise `Blocked`; else raise `GuardBroken`.
  - `PlayerCombat.TryAttack` returns false while `IsBlocking`.
  - `PlayerController` gets `MoveScale` (1 by default; `PlayerBlock` sets 0.5 while blocking), multiplied into the velocity.
  - `GameManager` refills stamina where the level-clear heal happens, and at run start.
- [ ] Full suite green.

### Task 4: Block presentation

**Files:**
- Modify `Editor/Builders/CharacterBuilder.cs` (player `Art.DefendStart/DefendMaintain/DefendHit` = W("DefendStart") etc.; params `Blocking` bool and `BlockHit` trigger; UpperBody states `BlockStart` → `BlockHold` (loop), `BlockHit` → `BlockHold`, exit to rest when !Blocking or Dead).
- Modify `Scripts/Characters/CharacterAnimator.cs` (`BlockingId`, `BlockHitId`; `OnDamaged` sets BlockHit instead of Hit when `info.Blocked`).
- Modify `Scripts/UI/HUDView.cs` (`staminaFill`, `staminaRow` with a CanvasGroup fade) and `Editor/Builders/UIBuilder.cs` (6 px stamina row under the dodge row, `t.brassHi` fill).
- Modify `Scripts/Audio/AudioLibrary.cs` (`block`, `guardBreak`, `weaponSwap` SoundSets), `Editor/Builders/AudioBuilder.cs` (block "metalClick", guardBreak "chop", weaponSwap "drawKnife1..3"; if one doesn't exist, use one from the folder listing) and `Scripts/Audio/GameSounds.cs`.
- Spark: `PlayerBlock` spawns the sword's `hitVfxPrefab` (CFXR hit) at the chest in front on `Blocked`. No new asset.
- Tests: `UIPrefabTests` asserts `staminaFill`; `AudioLibraryTests` (or the existing audio test) checks the new slots are filled.

Steps:
- [ ] Tests first (UIPrefab, audio slots, controller has `Blocking` param and a `BlockHold` state). FAIL.
- [ ] Builders and glue. Rebuild Prefabs, GameUI and Audio. PASS. Full suite green.

### Task 5: Sword combo

**Files:**
- Create `Scripts/Player/SwordCombo.cs` and `Tests/EditMode/SwordComboTests.cs`.
- Modify `PlayerCombat.cs` and `Scripts/Characters/ArmPose.cs` (mirrored slash for step 2, thrust pose for step 3).

**Interfaces:**
- `SwordCombo`:
  - `const float Window = 0.6f, FinisherDamage = 1.5f, FinisherKnockback = 3f, FinisherWindup = 0.18f, FinisherHitStop = 1.5f`;
  - `int Next(float sinceReady)` returns step 1..3 (cycles; `sinceReady > Window` → 1); `void Reset()`; `int Step`.

Steps:
- [ ] Tests: 1→2→3→1 within the window; 0.61 s late → 1; `Reset` → 1; after a reset, step 2 needs a new hit 1.
- [ ] FAIL → implement → PASS.
- [ ] `PlayerCombat`:
  - track `sinceReady` (time since the cooldown hit 0);
  - for `weapon.id == "sword"`, `CurrentAttack.ComboStep = combo.Next(sinceReady)`; step 3 → Windup 0.18, Animation 1, DamageScale 1.5, KnockbackAdd 3;
  - the stats copy carries Damage × scale and Knockback + add;
  - `HitWeight` multiplies hit-stop by 1.5 on step 3;
  - reset on dodge, cancel, weapon change and death.
- [ ] `ArmPose.OnAttackStarted`, sword:
  - step 2 → slash with `mirror = -1` (angles negated in `PoseSlash`);
  - step 3 → `spearElapsed` path (`PoseSpear`) instead of the slash.
- [ ] Full suite green.

### Task 6: Swap feel

**Files:**
- Create `Scripts/Player/SwapPop.cs` and `Tests/EditMode/SwapPopTests.cs`.
- Modify `PlayerWeaponVisual.cs`, `PlayerCombat.cs` (event `Action Swapped`), `HUDView.cs` (flash) and `GameSounds.cs`.

**Interfaces:**
- `SwapPop.Scale(float t)`: 0 → 0; 0.18 s → 1.1 at peak; ≥ 0.3 → 1. `const float Duration = 0.3f`. The out-shrink of the old model is skipped, because the model is replaced at once.
- `SwapPop.Flash(float t)` 1 → 0 over 0.3 s.

Steps:
- [ ] Tests: Scale(0)=0, Scale(0.3)=1, peak > 1 somewhere in (0.1, 0.25), monotonic up to the peak; Flash(0)=1, Flash(0.3)=0.
- [ ] FAIL → implement → PASS.
- [ ] `TrySwap` raises `Swapped`:
  - `PlayerWeaponVisual` scales `mainHandMount` by `SwapPop.Scale` for 0.3 s;
  - `HUDView` lerps the weapon and reserve text colour toward white by `Flash`;
  - `GameSounds` plays `weaponSwap`.
- [ ] Full suite green.

### Task 7: Docs and play checks

- [ ] `docs/razef-design.md`: controls (right click = block for melee, hold-release for the bow), §4 (draw, combo), a new block + stamina section, HUD, history, test count.
- [ ] CLAUDE.md (git-ignored): the PlayerCombat/CurrentAttack, PlayerBlock and combo notes.
- [ ] Play checks (paused stepping):
  1. Bow: hold 0.6 s and release → projectile speed 35, damage 12 on a dummy; tap → about 2.4.
  2. Block: with the sword, blocking (`DebugHoldAimZoom(true)`), an enemy hit from the front → about 30% damage and stamina down; from behind → full; stamina at 0 → guard break.
  3. Combo: three clicks → damage 15, 15, 22.5.
  4. Swap: Q → the mount scales and the HUD flashes.
  5. Console clean. Captures.
- [ ] Hand over the commit commands.
