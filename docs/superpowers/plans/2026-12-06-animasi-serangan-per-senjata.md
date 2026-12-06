# Animasi Serangan per Senjata Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Each weapon plays its own attack clip, and its damage, VFX and sound land on the frame the hand or weapon reaches the target after a short per-weapon windup (approach B).

**Architecture:** `WeaponDefinition` gains `windup` and `attackAnimation`. `PlayerCombat` delays `Fire` by the windup through the existing `DelayThenFire`. The player's controller gets a third attack clip (`Attack04`) and per-clip start/impact fractions: Any-State transitions start at `offset = start`, and `CharacterAnimator` sets `AttackSpeed` so the impact frame lands at the windup.

**Tech Stack:** Unity 6000.6.10f1, C#, Mecanim (AnimatorController built by `CharacterBuilder`), NUnit EditMode via `TestRunnerBridge`, Unity MCP Play-mode checks.

**Spec:** `docs/superpowers/specs/2026-12-06-animasi-serangan-per-senjata-design.md`

## Global Constraints

- Windups [Asumsi]: fists 0.10 s, sword 0.12 s, spear 0.20 s, hammer 0.35 s, bow 0.10 s, staff 0 (its GDD cast delay 0.2 s is its windup).
- Animations: 0 = `Attack01` (fists, sword), 1 = `Attack02Start` (spear, bow, staff), 2 = `Attack04` (hammer).
- Clip fractions (start → impact): `Attack01` 0.25 → 0.53, `Attack02Start` 0.55 → 0.90, `Attack04` 0 → 0.48.
- `AttackSpeed` = (impact − start) × clip length ÷ windup, clamped 0.5–3. With no windup, the old fit to the attack duration applies.
- Cooldowns and damage stay at the GDD numbers; cooldown counts from the click.
- An attack is dropped if the player dies or is dodging when it lands; its direction is the crosshair's at impact.
- Enemies are unchanged. Builders own the controller and prefab: rebuild the player in a temporary additive scene, then restore the noise `AC_player.controller` rebuild IDs only if no state changed. No `.cs` edits in Play mode. No build. The user runs git.

## Review Focus

- **Attack pressed while a previous windup is pending:** nothing extra fires. Cooldown ≥ windup for every weapon (Task 1 test `Windup_NeverExceedsCooldown`).
- **Pause mid-windup:** the hit waits (scaled `WaitForSeconds`) and lands after the resume. Task 3 Play-mode check with `timeScale 0` for 10 frames mid-windup.
- **Weapon swapped at the altar mid-windup:** the pending hit uses the stats captured at the click and does not throw. Task 3 Play-mode check: equip during a windup.
- **Dodge or death during the windup:** no damage (Task 3 Play-mode check).
- **Speed clamp:** a windup so short that the speed would pass 3 still plays (impact slightly late), with no division by zero (Task 2 test `SpeedToImpact_ClampsAndHandlesZero`).

---

### Task 1: Windup data and delayed hits

**Files:**
- Modify: `Assets/_Game/Scripts/Stats/WeaponDefinition.cs`, `Assets/_Game/Scripts/Player/PlayerCombat.cs`, `Assets/_Game/Editor/Builders/DataAssetBuilder.cs`
- Data: `Assets/_Game/Data/Weapons/Weapon_*.asset` (set through `SerializedObject`)
- Test: `Assets/_Game/Tests/EditMode/WeaponDataTests.cs`, `Assets/_Game/Tests/EditMode/WeaponBuffVisualTests.cs` (replace `HammerSwingDelay_MatchesOverheadSlamTiming`)

**Interfaces:**
- Produces:
  - `WeaponDefinition.windup` (`float`, seconds) and `WeaponDefinition.attackAnimation` (`int`);
  - `PlayerCombat.WindupFor(WeaponDefinition weapon, ComputedStats stats) : float`, static: the staff's `CastDelay` for `MagicProjectile`, otherwise `weapon.windup`.
  - `PlayerCombat.HammerSwingDelay` is removed.

- [ ] **Step 1: Failing tests** in `WeaponDataTests`:
  - `[TestCase("fists",0.10f,0)] [TestCase("sword",0.12f,0)] [TestCase("spear",0.20f,1)] [TestCase("hammer",0.35f,2)] [TestCase("bow",0.10f,1)] [TestCase("staff",0f,1)] Weapon_WindupAndAnimation(id, windup, anim)`;
  - `Windup_NeverExceedsCooldown`: for every weapon, `WindupFor(w, stats) < w.attackCooldown`.
  - Replace the hammer test with `Hammer_WindupIsTheOverheadSlam`: `LoadWeapon("hammer").windup == 0.35`.
- [ ] **Step 2: Run** `WeaponDataTests` → compile FAIL.
- [ ] **Step 3: Implement.**
  - Add the two fields under the existing timing fields.
  - `TryAttack`: `float delay = WindupFor(...)`. Raise `CastStarted` only for `MagicProjectile`. `delay > 0` → `DelayThenFire`, else `Fire`.
  - Add `windup:` / `anim:` parameters to the builder's `Weapon(...)` with the values above.
  - Set the six assets through `SerializedObject` and save.
- [ ] **Step 4: Run** the class, then the full suite → PASS.

### Task 2: Per-weapon clips with the impact on the windup

**Files:**
- Modify: `Assets/_Game/Editor/Builders/CharacterBuilder.cs` (player `Attacks` + fractions, transition offsets), `Assets/_Game/Scripts/Characters/CharacterAnimator.cs`
- Generated: `Assets/_Game/Art/Animators/AC_player.controller`, `Assets/_Game/Prefabs/Player/Player.prefab`
- Test: `Assets/_Game/Tests/EditMode/CharacterPrefabTests.cs`

**Interfaces:**
- Consumes: `WeaponDefinition.attackAnimation`, `PlayerCombat.WindupFor` (Task 1).
- Produces:
  - `CharacterAnimator.attackStart`, `attackImpact` (`float[]`, per attack clip, set by the builder);
  - `static float CharacterAnimator.SpeedToImpact(float clipLength, float start, float impact, float timeToImpact)`;
  - `CharacterAnimator.PlayAttackAt(int index, float timeToImpact)`.

- [ ] **Step 1: Failing tests:**
  - `SpeedToImpact_MatchesTheWindup`: `(1f,.25f,.53f,.12f)` ≈ 2.333; `(1.333f,0f,.48f,.35f)` ≈ 1.828; `(0.667f,.55f,.90f,.2f)` ≈ 1.167.
  - `SpeedToImpact_ClampsAndHandlesZero`: `(1f,.25f,.53f,.05f)` = 3; `(1f,.25f,.53f,0f)` = 3.
  - `Player_HasThreeAttackClipsStartingAtTheirWindup`: the upper layer has `Attack0/1/2` with clips `Attack01/Attack02Start/Attack04`; each Any-State transition into `AttackN` has `offset` = 0.25/0.55/0; the player's `CharacterAnimator.attackImpact` = {0.53, 0.90, 0.48}.
- [ ] **Step 2: Run** `CharacterPrefabTests` → FAIL.
- [ ] **Step 3: Implement.**
  - Player `Art.Attacks = { W("Attack01"), W("Attack02Start"), W("Attack04") }` plus parallel `AttackStart`/`AttackImpact` arrays. Enemies leave both empty (offset 0, old fit).
  - `Controller` sets `enter.offset`.
  - `AddModel` copies the fractions onto `CharacterAnimator`.
  - `OnPlayerAttack` → `PlayAttackAt(weapon.attackAnimation, WindupFor(...))` when the windup > 0, else the old `PlayAttack`.
  - Rebuild the player prefab.
- [ ] **Step 4: Run** → PASS; full suite → PASS.

### Task 3: Play-mode verification, docs

- [ ] For each weapon, with a training dummy in reach:
  - first damage at windup ± 0.02 s;
  - right hand at its impact pose (furthest forward / lowest, as measured in the spec) at windup ± 0.04 s;
  - capture sheet `Temp/Captures/step2_*.png`.
- [ ] Review Focus checks:
  - pause mid-windup → the hit lands after the resume;
  - dodge mid-windup → no damage;
  - equip a new weapon mid-windup → no exception.
- [ ] `docs/razef-design.md`: weapon table windup line, §17 animations, history. `CLAUDE.md` (local): one line. Full suite → PASS.
