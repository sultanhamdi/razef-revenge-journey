# Razef's Revenge Journey: Greybox Prototype Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a playable greybox prototype that covers the whole loop: Safe Room, Levels 1–5, MathGate, three utility-AI enemy types, and the F1 AI Debug Mode. It uses only Unity primitives (no art assets).

**Architecture:** There is one `Game` scene holding persistent systems: GameManager, Player, Camera, and UI. Each level is a prefab that `LevelManager` instantiates, and the NavMesh is baked at runtime. Every number lives in a ScriptableObject. Core logic is plain C# so EditMode tests can cover it: stat math, choice generation, utility scoring, game flow, flank and cover math. MonoBehaviours stay thin. Enemies are built from modules (Perception, Memory, Motor, UtilityBrain + FSM states), and a per-level `EnemySquad` coordinates them. Editor "builder" scripts generate all data assets, prefabs and the scene so the content can be reproduced.

**Tech Stack:**
- Unity 6000.6.0f1, URP 17.7
- Input System 1.20 (project-wide actions)
- AI Navigation 2.0.14 (`NavMeshSurface`)
- uGUI 2.6 + TextMeshPro
- Test Framework 1.8 (NUnit, EditMode)
- Unity MCP (`mcp__unity-mcp__Unity_RunCommand`, `Unity_GetConsoleLogs`, `Unity_Camera_Capture`) for Editor operations

**Spec:** [docs/razef-design.md](../../razef-design.md). It's written in Indonesian. Section numbers below (§) point into it. When the plan and the spec disagree, the spec wins. Fix the plan.

## Global Constraints

- All project code lives under `Assets/_Game/` with namespace `Razef.<Area>`. There are three assemblies: `Razef.Runtime`, `Razef.Editor` (Editor platform only), and `Razef.Tests.EditMode`.
- **Domain reload and scene reload are disabled on entering Play Mode** (`EnterPlayModeOptions: 3`). Every `static` field must be reset in a `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]` method. Every event subscription must be removed in `OnDisable`/`OnDestroy`.
- Input goes only through `InputSystem.actions` (the project-wide asset `Assets/InputSystem_Actions.inputactions`, map `Player`). Don't use `UnityEngine.Input`. `Keyboard.current` is allowed only for the 1–4 choice keys.
- Layers: **6 `Player`, 7 `Enemy`, 8 `Obstacle`, 9 `Projectile`**. They're exposed as constants in `Razef.Core.Layers`.
- Gameplay timing uses `Time.deltaTime`/`Time.time`, so it freezes at `timeScale 0`. UI that runs while paused uses unscaled time.
- Gameplay numbers come from ScriptableObjects, never from literals in MonoBehaviours. The values come from spec §3–§7.
- Number formatting: stat values in the UI use a comma decimal separator (`30,6`, from `StatPreview.FormatNumber`). Debug utility scores use a dot (`0.90`).
- Create `.meta`-bearing assets only through the Editor: builders, `AssetDatabase`, or a refresh after writing `.cs` files. Don't hand-write `.meta` files.
- **Never `git push`.** Commit only if the user approved commits for this run. Use the local branch `prototype/greybox`. Stage explicit paths only, because the working tree has unrelated pre-existing changes (ProjectSettings, deleted `Assets/Editor/HubForceResolve.cs`) that must not be swept into commits.
- When a task changes a design decision, update `docs/razef-design.md` (in Indonesian) in the same task.

### How to compile and run tests (used by every task)

1. **Compile:**
   - Call MCP `Unity_RunCommand` with a `CommandScript` whose body is `AssetDatabase.Refresh();`.
   - Then call `Unity_GetConsoleLogs` (`logTypes: "error"`). Expected: no compile errors. The MCP connection can drop during the domain reload after compiling; retry the call.
2. **Test:** call `Unity_RunCommand` with this body:
   ```csharp
   System.Type.GetType("Razef.Editor.TestRunnerBridge, Razef.Editor")
       .GetMethod("RunEditMode").Invoke(null, new object[] { "<filter>" });
   ```
   Then read the results with `cat Temp/razef-test-results.txt`. Expected: the first line is `RESULT: PASS`. `<filter>` is a full class name such as `Razef.Tests.StatCalculatorTests`, or `""` for all tests.
3. **Play-mode check:** use `Unity_RunCommand` with `EditorApplication.isPlaying = true`, then RunCommand snippets that call public methods. Use `Unity_Camera_Capture` for screenshots and `Unity_GetConsoleLogs` for errors and warnings. Exit with `EditorApplication.isPlaying = false`.

## Review Focus

1. **Pausing:** while the choice panel is open (`timeScale 0`), enemies, projectiles and cooldowns are frozen, but the 1–4 keys and mouse clicks still work. After a pick, `timeScale` is back to 1. Esc doesn't open the pause menu over the choice panel. (Task 15)
2. **Death and last kill in the same frame:** the player dying on the same frame the last enemy dies must end in Game Over. It must not heal the player or show the Altar or Victory. (Task 14)
3. **Restarting** (Restart button, or entering Play Mode again with domain reload off) must start clean: no leftover static debug state, no duplicate event handlers, and `timeScale` back to 1. (Tasks 14, 16)
4. **No valid cover, flank point or path:** an enemy with no hidden cover, an off-NavMesh flank point, or knockback toward a wall falls back to another action. It must never freeze or get a NaN destination. (Tasks 6, 11, 13)
5. **Mouse aim ray misses the ground** (parallel or upward ray, cursor outside the window): the player keeps the last aim point. It must not rotate to NaN. (Task 8)

---

### Task 1: Project infrastructure

**Files:**
- Create: `Assets/_Game/Scripts/Razef.Runtime.asmdef`. References: `Unity.InputSystem`, `Unity.AI.Navigation`, `Unity.TextMeshPro`, `UnityEngine.UI`. rootNamespace `Razef`.
- Create: `Assets/_Game/Editor/Razef.Editor.asmdef`. Editor only. References: `Razef.Runtime`, `Unity.AI.Navigation`, `Unity.TextMeshPro`, `UnityEngine.UI`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`.
- Create: `Assets/_Game/Tests/EditMode/Razef.Tests.EditMode.asmdef`. Editor only. References: `Razef.Runtime`, `Razef.Editor`, `UnityEngine.TestRunner`, `UnityEditor.TestRunner`, `Unity.AI.Navigation`. `overrideReferences: true`, `precompiledReferences: ["nunit.framework.dll"]`, `defineConstraints: ["UNITY_INCLUDE_TESTS"]`.
- Create: `Assets/_Game/Editor/TestRunnerBridge.cs`
- Create: `Assets/_Game/Scripts/Core/Layers.cs`
- Create: `Assets/_Game/Tests/EditMode/SmokeTests.cs`
- Modify: `Assets/InputSystem_Actions.inputactions` (map `Player`)
- Modify (via MCP): `ProjectSettings/TagManager.asset` layers 6–9, TMP Essential Resources import

**Interfaces:**
- Produces:
  - `Razef.Editor.TestRunnerBridge.RunEditMode(string filter)`
  - `Razef.Core.Layers { const int Player=6, Enemy=7, Obstacle=8, Projectile=9; static int Mask(params int[] layers) }`
  - Input actions `Player/Aim` (Value Vector2, `<Pointer>/position`), `Player/Dodge` (Button, `<Keyboard>/space`), `Player/ToggleDebug` (Button, `<Keyboard>/f1`), `Player/Pause` (Button, `<Keyboard>/escape`). `Player/Interact` has **no Hold interaction**.

- [ ] **Step 1: Create the branch.** Run `git checkout -b prototype/greybox`. Expected: `Switched to a new branch`.
- [ ] **Step 2: Write the asmdefs and the failing smoke test.**
  ```csharp
  namespace Razef.Tests {
    public class SmokeTests {
      [Test] public void Layers_MatchProjectLayers() {
        Assert.AreEqual("Player", LayerMask.LayerToName(Razef.Core.Layers.Player));
        Assert.AreEqual("Enemy", LayerMask.LayerToName(Razef.Core.Layers.Enemy));
        Assert.AreEqual("Obstacle", LayerMask.LayerToName(Razef.Core.Layers.Obstacle));
        Assert.AreEqual("Projectile", LayerMask.LayerToName(Razef.Core.Layers.Projectile));
      }
      [Test] public void InputActions_HaveGameplayActions() {
        foreach (var a in new[] { "Player/Move", "Player/Aim", "Player/Attack", "Player/Dodge", "Player/Interact", "Player/ToggleDebug", "Player/Pause" })
          Assert.IsNotNull(UnityEngine.InputSystem.InputSystem.actions.FindAction(a), a);
        Assert.IsTrue(string.IsNullOrEmpty(UnityEngine.InputSystem.InputSystem.actions.FindAction("Player/Interact").interactions));
      }
    }
  }
  ```
- [ ] **Step 3: Implement `TestRunnerBridge.RunEditMode(string filter)`.**
  - Use `ScriptableObject.CreateInstance<TestRunnerApi>()`, register an `ICallbacks` implementation, and call `Execute(new ExecutionSettings(new Filter { testMode = TestMode.EditMode, groupNames = string.IsNullOrEmpty(filter) ? null : new[] { "^" + Regex.Escape(filter) } }) { runSynchronously = true })`.
  - In `RunFinished`, write `Temp/razef-test-results.txt` with line 1 `RESULT: PASS <passed>/<total>` or `RESULT: FAIL <passed>/<total>`, followed by one line per failed test: `FAIL <FullName>: <Message>`.
  - Also add menu item `Razef/Run EditMode Tests` that calls `RunEditMode("")`.
- [ ] **Step 4: Compile and run.** Expected: `RESULT: FAIL 0/2`. The layers and actions don't exist yet, which proves the bridge works.
- [ ] **Step 5: Add the layers, actions and TMP resources.**
  - Use an MCP RunCommand that edits `TagManager.asset` through `SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0])` and sets `layers` 6–9.
  - Edit the `.inputactions` JSON: add the 4 actions and their bindings with fresh GUID ids, in group `Keyboard&Mouse`, and clear `Interact.interactions`.
  - Call `TMPro.TMP_PackageResourceImporter.ImportResources(true, false, false)`.
  - Write `Layers.cs`.
- [ ] **Step 6: Compile and run `Razef.Tests.SmokeTests`.** Expected: `RESULT: PASS 2/2`.
- [ ] **Step 7: Commit** (if approved): the asmdefs, `TestRunnerBridge.cs`, `Layers.cs`, `SmokeTests.cs`, `Assets/InputSystem_Actions.inputactions`, `ProjectSettings/TagManager.asset`, `Assets/TextMesh Pro/`, and the matching `.meta` files. Message: `chore: project infrastructure (asmdefs, test bridge, layers, input actions)`.

---

### Task 2: Stat core

**Files:**
- Create: `Assets/_Game/Scripts/Stats/StatTypes.cs`. Contains `StatType`, `ModifierOp`, `StatModifier`, `AttackType`.
- Create: `Assets/_Game/Scripts/Stats/WeaponDefinition.cs`
- Create: `Assets/_Game/Scripts/Stats/BuffDefinition.cs`
- Create: `Assets/_Game/Scripts/Stats/ComputedStats.cs`
- Create: `Assets/_Game/Scripts/Stats/StatCalculator.cs`. Contains `PlayerBase`, `StatCalculator`, `DamageMath`.
- Test: `Assets/_Game/Tests/EditMode/StatCalculatorTests.cs`
- Test: `Assets/_Game/Tests/EditMode/TestData.cs`. Helper with in-memory `Weapon(...)` and `Buff(...)` factories, and asset loaders `LoadWeapon(id)` and `LoadBuff(id)` (`AssetDatabase.FindAssets("t:WeaponDefinition")`, matched by `id`).

**Interfaces:**
- Produces (namespace `Razef.Stats`):
  - `enum StatType { MaxHP, Damage, AttackCooldown, Range, MovePercent, MoveMultiplier, Defense, AoERadius, CastDelay, ProjectileCount, Lifesteal, Knockback, HomingAngle }`
  - `enum ModifierOp { Add, Set, Multiply }`
  - `[Serializable] struct StatModifier { public StatType stat; public ModifierOp op; public float value; }`
  - `enum AttackType { MeleeArc, Pierce, Radial, Projectile, MagicProjectile }`
  - `class WeaponDefinition : ScriptableObject`. Public fields: `id, displayName, color, attackType, damage, attackCooldown, range, movePercent, defense, aoeRadius, castDelay, knockback, projectileSpeed, arcAngle, pierceWidth, spreadAngle, isUnarmed, BuffDefinition[] buffs`.
  - `class BuffDefinition : ScriptableObject`. Public fields: `id, displayName, benefitText, tradeoffText, isUniqueEffect, StatModifier[] modifiers`.
  - `class ComputedStats`. Read-only properties: `MaxHP, Damage, AttackCooldown, Range, MoveSpeed, Defense, AoERadius, CastDelay, Lifesteal, Knockback, HomingAngle, ProjectileSpeed, ArcAngle, PierceWidth, SpreadAngle` (float); `ProjectileCount` (int); `AttackType`. Derived: `bool IsMelee` (MeleeArc, Pierce or Radial) and `float Reach` (Radial → AoERadius, otherwise Range).
  - `static class PlayerBase { const float MaxHP = 100f, MoveSpeed = 5f; }`
  - `static ComputedStats StatCalculator.Compute(WeaponDefinition weapon, IReadOnlyList<BuffDefinition> buffs)`
  - `static float DamageMath.DamageTaken(float incoming, float defense)`, which returns `incoming * (1 - Clamp(defense, -1, 0.75))`.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void Defense_AddsPoints_FromWeaponAndBuff() =>  // weapon defense 0.10, buff Add -0.40
      Assert.AreEqual(-0.30f, Compute(W(defense: 0.10f), B(Mod(StatType.Defense, ModifierOp.Add, -0.40f))).Defense, 1e-4f);
  [Test] public void Defense_ClampsAt75Percent() =>             // 0.20 + 0.60
      Assert.AreEqual(0.75f, Compute(W(defense: 0.20f), B(Mod(StatType.Defense, ModifierOp.Add, 0.60f))).Defense, 1e-4f);
  [Test] public void Multiply_StacksMultiplicatively() {        // 15 x1.7 x1.7
      var heavy = B(Mod(StatType.Damage, ModifierOp.Multiply, 1.7f));
      Assert.AreEqual(43.35f, Compute(W(damage: 15f), heavy, heavy).Damage, 1e-3f); }
  [Test] public void Set_AppliesAfterAdd() =>                  // movePercent -0.20, Set 0 -> 5.0
      Assert.AreEqual(5f, Compute(W(movePercent: -0.20f), B(Mod(StatType.MovePercent, ModifierOp.Set, 0f))).MoveSpeed, 1e-4f);
  [Test] public void MoveSpeed_CombinesPercentAndMultiplier() =>  // 5 x 1.15 x 1.3
      Assert.AreEqual(7.475f, Compute(W(movePercent: 0.15f), B(Mod(StatType.MoveMultiplier, ModifierOp.Multiply, 1.3f))).MoveSpeed, 1e-3f);
  [Test] public void MaxHP_StartsAtPlayerBase() => Assert.AreEqual(100f, Compute(W()).MaxHP);
  [TestCase(10f, -0.3f, 13f)] [TestCase(10f, 0.9f, 2.5f)] [TestCase(10f, -2f, 20f)]
  public void DamageTaken_UsesClampedDefense(float inc, float def, float expected) =>
      Assert.AreEqual(expected, DamageMath.DamageTaken(inc, def), 1e-4f);
  ```
- [ ] **Step 2: Compile and run `Razef.Tests.StatCalculatorTests`.** Expected: compile errors (types missing), which counts as failing.
- [ ] **Step 3: Implement the types and `StatCalculator.Compute`.**
  - Start each stat from its base: the weapon fields, `PlayerBase.MaxHP`, `MoveMultiplier = 1`, and `ProjectileCount = 1`.
  - For each stat, apply all `Add` modifiers, then the last `Set`, then the product of all `Multiply` modifiers.
  - Compute `MoveSpeed = PlayerBase.MoveSpeed * (1 + MovePercent) * MoveMultiplier`.
  - Clamp Defense to [-1, 0.75]. Round `ProjectileCount` to an int.
- [ ] **Step 4: Compile and run.** Expected: `RESULT: PASS 9/9`.
- [ ] **Step 5: Commit** (if approved): `feat: stat core (modifiers, calculator, damage math)`.

---

### Task 3: Weapon and buff data assets

**Files:**
- Create: `Assets/_Game/Editor/Builders/DataAssetBuilder.cs`. Has menu `Razef/Build/Data Assets` and method `public static void BuildWeaponsAndBuffs(bool overwrite)`.
- Create (generated): `Assets/_Game/Data/Weapons/Weapon_{Fists,Sword,Bow,Spear,Hammer,Staff}.asset`
- Create (generated): `Assets/_Game/Data/Buffs/Buff_{Bloodthirsty,DualWield,HeavyBlade,SpreadShot,SniperString,AgilityDraw,PhalanxStance,LongReach,LightningThrust,Earthquake,BerserkerSmash,LightweightAlloy,Overcharge,ManaShield,HomingMissile}.asset`
- Test: `Assets/_Game/Tests/EditMode/WeaponDataTests.cs`, `BuffDataTests.cs`

**Interfaces:**
- Consumes: Task 2 types.
- Produces:
  - Weapon ids: `fists, sword, bow, spear, hammer, staff`.
  - Buff ids: `bloodthirsty, dual_wield, heavy_blade, spread_shot, sniper_string, agility_draw, phalanx_stance, long_reach, lightning_thrust, earthquake, berserker_smash, lightweight_alloy, overcharge, mana_shield, homing_missile`.
  - Display names come from spec §3.2 and §4 (`Tinju, Pedang, Panah, Tombak, Palu, Tongkat Sihir`). Buff `benefitText`/`tradeoffText` are copied from the spec §5.2 table.
  - `isUniqueEffect = true` only for `spread_shot`, `lightweight_alloy` and `homing_missile`.
  - Modifier mapping:
    - "×N" → `Multiply` on the matching stat.
    - "Defense ±N poin" → `Add` on Defense.
    - "Jeda cast +1,0 s" → `Add` on CastDelay.
    - "Lifesteal +5%" → `Add` on Lifesteal.
    - Spread Shot → `Set ProjectileCount 3`.
    - Homing → `Set HomingAngle 45`.
    - Lightweight Alloy → `Set MovePercent 0` and `Set Knockback 0`.
  - Weapon extras: `arcAngle` is 90 for fists and sword. `pierceWidth` is 1 for spear. `spreadAngle` is 30 for bow. `projectileSpeed` is 25 for bow and 15 for staff. `aoeRadius` is 3.5 for hammer (`range` is also 3.5) and 2.5 for staff. `knockback` is 8 for hammer. Any field not listed is 0.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  // WeaponDataTests: id, range, cooldown, movePercent, defense, damage
  [TestCase("fists", 1.5f, 0.4f, 0f, 0f, 10f)]   [TestCase("sword", 2.5f, 0.5f, 0f, 0.10f, 15f)]
  [TestCase("bow", 15f, 0.3f, 0.15f, -0.15f, 12f)] [TestCase("spear", 4.5f, 0.8f, -0.05f, 0f, 18f)]
  [TestCase("hammer", 3.5f, 1.5f, -0.20f, 0.20f, 30f)] [TestCase("staff", 12f, 1.0f, 0f, 0f, 25f)]
  public void Weapon_MatchesSpec(string id, float range, float cd, float move, float def, float dmg) { /* assert each field, delta 1e-4 */ }
  [Test] public void Staff_HasCastDelay() => Assert.AreEqual(0.2f, LoadWeapon("staff").castDelay, 1e-4f);
  [Test] public void ArmedWeapons_HaveThreeBuffs_AtMostOneUnique() { /* 5 armed: buffs.Length==3, count(isUniqueEffect)<=1 */ }
  [Test] public void Fists_IsUnarmed_WithNoBuffs() { /* isUnarmed && buffs.Length==0; other weapons !isUnarmed */ }

  // BuffDataTests: Compute(weapon, [buff]) — one case per buff (stat values after the buff)
  // sword+bloodthirsty: MaxHP 70, Lifesteal 0.05     | sword+dual_wield: AttackCooldown 0.25, Defense -0.30
  // sword+heavy_blade: Damage 25.5, MoveSpeed 3.75   | bow+spread_shot: ProjectileCount 3, Range 7.5
  // bow+sniper_string: Damage 30, AttackCooldown 0.48| bow+agility_draw: MoveSpeed 7.475, Damage 8.4
  // spear+phalanx_stance: Defense 0.60, MoveSpeed 2.85 | spear+long_reach: Range 7.875, AttackCooldown 1.04
  // spear+lightning_thrust: AttackCooldown 0.24, Damage 10.8 | hammer+earthquake: AoERadius 7.0, Damage 18
  // hammer+berserker_smash: Damage 66, Defense -0.30 | hammer+lightweight_alloy: MoveSpeed 5.0, Knockback 0
  // staff+overcharge: Damage 50, CastDelay 1.2       | staff+mana_shield: Defense 0.50, Range 7.2
  // staff+homing_missile: HomingAngle 45, Damage 15
  ```
  Write these as `[TestCase]` rows over `(weaponId, buffId, StatType a, float expectedA, StatType b, float expectedB)`. Read the value through a `ComputedStats` accessor switch. Use `MoveSpeed`/`ProjectileCount` cases where the comment names them.
- [ ] **Step 2: Compile and run both classes.** Expected: FAIL, because the assets aren't found.
- [ ] **Step 3: Implement `DataAssetBuilder.BuildWeaponsAndBuffs(bool overwrite)`.**
  - Create or update each asset with `AssetDatabase.CreateAsset`, or load the existing one and set its fields.
  - Link each armed weapon's `buffs` (Sword → bloodthirsty, dual_wield, heavy_blade; Bow → spread_shot, sniper_string, agility_draw; and so on, following spec §5.2).
  - Call `EditorUtility.SetDirty` and `AssetDatabase.SaveAssets`.
  - Run it through MCP: `Razef.Editor.DataAssetBuilder.BuildWeaponsAndBuffs(true)` (call it by reflection, like the bridge).
- [ ] **Step 4: Compile, run the builder, then run `Razef.Tests.WeaponDataTests` and `Razef.Tests.BuffDataTests`.** Expected: PASS for both.
- [ ] **Step 5: Commit** (if approved): `feat: weapon and buff data assets from GDD`.

---

### Task 4: Player build, choice generation and stat preview

**Files:**
- Create: `Assets/_Game/Scripts/Progression/PlayerBuild.cs`
- Create: `Assets/_Game/Scripts/Progression/ChoiceOption.cs`
- Create: `Assets/_Game/Scripts/Progression/ChoiceGenerator.cs`
- Create: `Assets/_Game/Scripts/Progression/StatPreview.cs`
- Test: `Assets/_Game/Tests/EditMode/PlayerBuildTests.cs`, `ChoiceGeneratorTests.cs`, `StatPreviewTests.cs`

**Interfaces:**
- Consumes: `WeaponDefinition`, `BuffDefinition`, `ComputedStats`, `StatCalculator` (Task 2) and the data assets (Task 3).
- Produces (namespace `Razef.Progression`):
  - `class PlayerBuild`:
    - `PlayerBuild(WeaponDefinition fists)`
    - Properties: `WeaponDefinition Weapon`, `IReadOnlyList<BuffDefinition> Buffs`, `bool IsUnarmed`, `bool EverArmed`, `ComputedStats Stats`
    - `event Action Changed`
    - `void Equip(WeaponDefinition w)` clears the buffs and sets `EverArmed |= !w.isUnarmed`.
    - `void AddBuff(BuffDefinition b)` throws `ArgumentException` if `b` isn't in `Weapon.buffs`.
    - `void Apply(ChoiceOption o)`
  - `enum ChoiceKind { NewWeapon, Buff, KeepUnarmed }`; `class ChoiceOption { ChoiceKind Kind; WeaponDefinition Weapon; BuffDefinition Buff; }`
  - `static List<ChoiceOption> ChoiceGenerator.ForSafeRoom(IReadOnlyList<WeaponDefinition> armed, System.Random rng)` returns 3 distinct NewWeapon options.
  - `static List<ChoiceOption> ChoiceGenerator.ForMathGate(PlayerBuild build, IReadOnlyList<WeaponDefinition> armed, System.Random rng)`:
    - Armed: 2 distinct NewWeapon options (never the current weapon), then 2 distinct Buff options from `Weapon.buffs`, excluding owned buffs with `isUniqueEffect`.
    - Unarmed: 4 distinct NewWeapon options, then `KeepUnarmed` last.
  - `static ComputedStats ChoiceGenerator.Preview(PlayerBuild build, ChoiceOption o)` returns the stats after applying `o` without changing the build. A new weapon starts without buffs. `KeepUnarmed` returns the current stats.
  - `struct StatDelta { string Label; string Before; string After; bool IsWorse; }`
  - `static List<StatDelta> StatPreview.Diff(ComputedStats before, ComputedStats after)`:
    - Includes only stats that changed (`|Δ| > 1e-4`).
    - Order: MaxHP, Damage, AttackCooldown, Range, MoveSpeed, Defense, AoERadius, CastDelay, ProjectileCount, Lifesteal, Knockback, HomingAngle.
    - Labels: `Max HP, Damage, Jeda Serang, Range, Move, Defense, Radius AoE, Jeda Cast, Proyektil, Lifesteal, Knockback, Homing`.
    - Lower is better only for AttackCooldown and CastDelay.
    - Defense and Lifesteal are formatted as percent (`-30%`). Times get the suffix ` s`.
  - `static string StatPreview.FormatNumber(float v)` returns `v.ToString("0.##", Invariant)` with `.` replaced by `,`.

- [ ] **Step 1: Write the failing tests.** Use the real assets via `TestData.LoadWeapon` and `LoadBuff`. Loop over seeds 0–49 for the random cases.
  ```csharp
  [Test] public void Equip_ClearsBuffs_AndMarksEverArmed() { /* fists build: EverArmed false; Equip(sword)+AddBuff(heavy_blade); Equip(bow) -> Buffs.Count==0, EverArmed true */ }
  [Test] public void AddBuff_FromOtherWeapon_Throws() { /* sword equipped, AddBuff(overcharge) -> ArgumentException */ }
  [Test] public void SafeRoom_OffersThreeDistinctArmedWeapons() { /* Count==3, all NewWeapon, distinct, none isUnarmed */ }
  [Test] public void MathGate_Armed_OffersTwoOtherWeaponsAndTwoOwnBuffs() { /* Count==4; [0..1] NewWeapon != current, distinct; [2..3] Buff, distinct, in current.buffs */ }
  [Test] public void MathGate_Unarmed_OffersFourWeaponsThenKeepUnarmed() { /* Count==5; [0..3] NewWeapon distinct; [4] KeepUnarmed */ }
  [Test] public void MathGate_ExcludesOwnedUniqueBuff() { /* bow + spread_shot owned -> no option is spread_shot; still 2 buffs */ }
  [Test] public void MathGate_AllowsRepeatingNumericBuff() { /* sword + heavy_blade owned -> heavy_blade can appear (exists seed where it does) */ }
  [Test] public void Preview_NewWeapon_DropsBuffs() { /* sword+heavy_blade, preview NewWeapon(spear) -> Damage 18 */ }
  [Test] public void Diff_HeavyBlade_ShowsDamageBetterMoveWorse() {
      // sword -> sword+heavy_blade
      // expect: {Damage, "15", "25,5", IsWorse=false}, {Move, "5", "3,75", IsWorse=true}, Count==2
  }
  [TestCase(30.6f, "30,6")] [TestCase(5f, "5")] [TestCase(0.475f, "0,48")]
  public void FormatNumber_UsesCommaDecimal(float v, string s) => Assert.AreEqual(s, StatPreview.FormatNumber(v));
  ```
- [ ] **Step 2: Compile and run the three classes.** Expected: compile errors, which counts as FAIL.
- [ ] **Step 3: Implement.** Pick random items with a Fisher–Yates shuffle over a copied list using the supplied `rng`. `Stats` is recomputed on every change, and `Changed` fires after `Equip`, `AddBuff` and `Apply`.
- [ ] **Step 4: Compile and run.** Expected: PASS.
- [ ] **Step 5: Commit** (if approved): `feat: player build, MathGate choice generation, stat preview`.

---

### Task 5: Enemy and level data, game config, threat estimate

**Files:**
- Create: `Assets/_Game/Scripts/AI/EnemyDefinition.cs`. Contains `EnemyArchetype` and `UtilityTuning`.
- Create: `Assets/_Game/Scripts/Levels/LevelDefinition.cs`. Contains `EnemyEntry`.
- Create: `Assets/_Game/Scripts/Core/GameConfig.cs`
- Create: `Assets/_Game/Scripts/Levels/ThreatEstimate.cs`
- Modify: `Assets/_Game/Editor/Builders/DataAssetBuilder.cs`. Add `BuildEnemiesLevelsConfig(bool overwrite)`, and make the menu item call both builders.
- Create (generated):
  - `Assets/_Game/Data/Enemies/Enemy_{Vanguard,VanguardElite,Shooter,Flanker}.asset`
  - `Assets/_Game/Data/Levels/Level_0_SafeRoom.asset`, `Level_1.asset` … `Level_5.asset`
  - `Assets/_Game/Data/GameConfig.asset`
- Test: `Assets/_Game/Tests/EditMode/EnemyDataTests.cs`, `LevelDataTests.cs`, `ThreatEstimateTests.cs`

**Interfaces:**
- Produces:
  - `enum Razef.AI.EnemyArchetype { Vanguard, Shooter, Flanker }`
  - `[Serializable] class Razef.AI.UtilityTuning`. Public float fields with these defaults (spec §7.2–§7.3):
    - General: `hysteresis 0.1`, `memoryDuration 8`, `squadShareWindow 0.5`, `patrolScore 0.15`, `searchScore 0.5`.
    - Vanguard: `chaseBase 0.4`, `chaseAggressionWeight 0.4`, `attackScore 0.9`, `holdAggressionThreshold 0.6`, `holdExtraDistance 0.5`, `lowDefPivot 0.1`, `lowDefRange 0.6`, `lowDefMaxBonus 0.5`, `highDmgPivot 15`, `highDmgRange 30`, `highDmgMaxPenalty 0.3`.
    - Shooter: `shootScore 0.7`, `coverMeleeScore 0.85`, `coverMeleeDistance 8`, `coverLowHpThreshold 0.5`, `coverSafeDuration 2.5`, `peekDuration 2.0`, `coverFatigueMultiplier 0.5`, `fleeScore 0.95`, `fleeDistance 4`.
    - Flanker: `flankScore 0.6`, `backstabScore 0.95`, `backstabMinAngle 90`, `flankRadius 3.5`, `flankAngle 135`, `backstabMultiplier 1.5`.
  - `class Razef.AI.EnemyDefinition : ScriptableObject`. Fields: `id, displayName, archetype, isElite, maxHP, damage, moveSpeed, attackRange, fovAngle, viewDistance, attackCooldown, windup, projectileSpeed, scale, color, UtilityTuning tuning, GameObject prefab`. Also `bool IsRanged => archetype == Shooter`.
  - `[Serializable] struct Razef.Levels.EnemyEntry { EnemyDefinition enemy; int count; }`
  - `class Razef.Levels.LevelDefinition : ScriptableObject`. Fields: `int levelNumber` (0 = Safe Room), `string displayName`, `GameObject prefab`, `EnemyEntry[] enemies`. Also `int TotalEnemies`.
  - `class Razef.Core.GameConfig : ScriptableObject`. Fields: `LevelDefinition[] levels` (index = level number, 0..5), `WeaponDefinition fists`, `WeaponDefinition[] armedWeapons` (5), `GameObject playerPrefab`, `GameObject uiPrefab`, `float clearHealPercent = 0.3f`.
  - `static string ThreatEstimate.Format(LevelDefinition level)`:
    - Format: `Threat Level: {melee} Melee, {ranged} Ranged ({breakdown})`.
    - The breakdown lists Vanguard (and Vanguard Elite) first, then Flanker, then Shooter. Each item is `{count} {displayName}`, joined by `, `. Zero counts are skipped.
  - Enemy display names: `Vanguard`, `Vanguard Elite`, `Shooter`, `Flanker`. Level display names come from spec §6 (`The Basics`, …).

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  // EnemyDataTests rows: id, hp, dmg, speed, range, fov, view, cooldown, windup
  // vanguard 60,15,3.5,2,110,12,1.5,0.4 | vanguard_elite 120,20,3.5,2,110,12,1.5,0.4 (isElite, scale 1.3)
  // shooter 40,10,4,12,90,18,1.2,0 (projectileSpeed 12) | flanker 30,12,6,1.5,140,12,1.0,0.2
  // LevelDataTests
  [Test] public void Levels_MatchGdd() {
      // L1 {vanguard:3}  L2 {vanguard:2, shooter:1}  L3 {vanguard:1, shooter:3}
      // L4 {vanguard:2, shooter:1, flanker:2}  L5 {vanguard_elite:2, shooter:2, flanker:1}  SafeRoom: none
  }
  [Test] public void EveryLevel_HasAtMostFiveEnemies() { /* TotalEnemies <= 5 for all */ }
  [Test] public void GameConfig_IsComplete() { /* levels.Length==6 and levels[i].levelNumber==i; armedWeapons.Length==5; fists.isUnarmed */ }
  // ThreatEstimateTests
  [Test] public void Level1() => Assert.AreEqual("Threat Level: 3 Melee, 0 Ranged (3 Vanguard)", Format(L(1)));
  [Test] public void Level4() => Assert.AreEqual("Threat Level: 4 Melee, 1 Ranged (2 Vanguard, 2 Flanker, 1 Shooter)", Format(L(4)));
  [Test] public void Level5() => Assert.AreEqual("Threat Level: 3 Melee, 2 Ranged (2 Vanguard Elite, 1 Flanker, 2 Shooter)", Format(L(5)));
  ```
- [ ] **Step 2: Compile and run.** Expected: FAIL.
- [ ] **Step 3: Implement the types and `BuildEnemiesLevelsConfig`, then run the builder.** The level `prefab` fields stay null until Task 10, and `playerPrefab`/`uiPrefab` stay null until Tasks 8 and 15.
- [ ] **Step 4: Compile and run the three classes.** Expected: PASS.
- [ ] **Step 5: Commit** (if approved): `feat: enemy/level data, game config, threat estimate`.

---

### Task 6: Utility scoring and AI math (pure)

**Files:**
- Create: `Assets/_Game/Scripts/AI/Utility/PlayerSnapshot.cs`, `UtilityContext.cs`, `ActionId.cs`, `ActionScores.cs`, `IUtilityScorer.cs`, `VanguardScorer.cs`, `ShooterScorer.cs`, `FlankerScorer.cs`, `UtilitySelector.cs`
- Create: `Assets/_Game/Scripts/AI/FlankMath.cs`, `CoverSelector.cs`, `EnemyMemory.cs`, `AttackTokenPool.cs`
- Test: `Assets/_Game/Tests/EditMode/VanguardScorerTests.cs`, `ShooterScorerTests.cs`, `FlankerScorerTests.cs`, `UtilitySelectorTests.cs`, `FlankMathTests.cs`, `CoverSelectorTests.cs`, `EnemyMemoryTests.cs`, `AttackTokenPoolTests.cs`

**Interfaces:**
- Consumes: `UtilityTuning` (Task 5).
- Produces (namespace `Razef.AI`):
  - `struct PlayerSnapshot`:
    - Vectors: `Position, Forward, Velocity`
    - Floats: `Defense, HpPercent, Damage, Reach, AttackCooldownRemaining`
    - Bool: `IsMelee`
  - `struct UtilityContext`:
    - Bools: `CanSeePlayer, IsAware, HasMemory, PlayerApproaching, HasValidCover, CoverFatigued, InAttackRange, HasAttackToken, IsBehindPlayer, AttackReady`
    - Floats: `DistanceToPlayer, SelfHpPercent, AttackRange`
    - `PlayerSnapshot Player`
  - `enum ActionId { Patrol, Search, Chase, Attack, Shoot, TakeCover, Flee, FlankPosition, Backstab }`
  - `class ActionScores`:
    - `void Clear()`, `void Set(ActionId, float)`, `float Get(ActionId)`
    - `IReadOnlyList<(ActionId id, float score)> Entries` lists only the ids that were set, in `ActionId` order.
  - `interface IUtilityScorer { void Score(in UtilityContext c, UtilityTuning t, ActionScores into); }`
  - `VanguardScorer : IUtilityScorer`:
    - `static float Aggression(in PlayerSnapshot p, UtilityTuning t)`
    - `static bool ShouldHold(in UtilityContext c, UtilityTuning t)`, which is true when `c.Player.IsMelee && Aggression < holdAggressionThreshold && c.Player.AttackCooldownRemaining <= 0`.
  - `ShooterScorer : IUtilityScorer`, `FlankerScorer : IUtilityScorer`
  - `static ActionId UtilitySelector.Pick(ActionScores s, ActionId current, float hysteresis)`:
    - The current action gets `+hysteresis`.
    - Ties keep the current action.
    - If every score is ≤ 0, it returns `Patrol`.
  - `static Vector3 FlankMath.FlankPoint(Vector3 playerPos, Vector3 playerForward, int side, float angleDeg, float radius)`:
    - `side` is −1 (left) or +1 (right).
    - The angle is measured from player forward, rotating toward `side`.
    - Uses the XZ plane. A zero forward falls back to `Vector3.forward`.
  - `static bool FlankMath.IsBehind(Vector3 playerPos, Vector3 playerForward, Vector3 enemyPos, float minAngleDeg)` (the comparison is inclusive)
  - `struct CoverCandidate { Vector3 Position; object ReservedBy; }`
  - `static int CoverSelector.Select(IReadOnlyList<CoverCandidate> c, object requester, Func<Vector3,bool> isHidden, Func<Vector3,float> pathLength)`:
    - Returns the index of the hidden candidate with the shortest finite path, among candidates that are unreserved or reserved by `requester`.
    - Returns −1 if there's none.
  - `class EnemyMemory`:
    - `Vector3 LastKnownPosition`, `bool HasPosition`, `float LastSeenTime`
    - `void Record(Vector3 pos, float time)`, `bool HasMemory(float now, float duration)`, `void Forget()`
  - `class AttackTokenPool`:
    - `AttackTokenPool(int max)`
    - `bool Request(object who)` is idempotent per holder.
    - `void Release(object who)`, `bool Holds(object who)`, `bool CanAcquire(object who)`

**Scoring rules** (spec §7.3; each scorer sets only its own archetype's actions):
- **Vanguard**
  - `Patrol = patrolScore`
  - `Search = HasMemory && !CanSeePlayer && !IsAware ? searchScore : 0`
  - `Chase = IsAware ? chaseBase + chaseAggressionWeight * Aggression : 0`
  - `Attack = InAttackRange && CanSeePlayer && HasAttackToken ? attackScore : 0`
  - `Aggression = 0.5 + clamp01((lowDefPivot - Def)/lowDefRange)*lowDefMaxBonus - clamp01((Dmg - highDmgPivot)/highDmgRange)*highDmgMaxPenalty`
- **Shooter**
  - `Patrol` and `Search` work as for Vanguard.
  - `Shoot = CanSeePlayer && Distance <= AttackRange ? shootScore*(0.5+0.5*SelfHp) : 0`
  - `TakeCover`:
    - It is 0 unless `IsAware && HasValidCover`.
    - Otherwise it is `max(SelfHp < coverLowHpThreshold ? 1 - SelfHp : 0, Player.IsMelee && Distance < coverMeleeDistance && PlayerApproaching ? coverMeleeScore : 0)`.
    - Multiply by `coverFatigueMultiplier` when `CoverFatigued`.
  - `Flee = IsAware && Distance < fleeDistance ? fleeScore : 0`
- **Flanker**
  - `Patrol` and `Search` work as for Vanguard.
  - `FlankPosition = IsAware ? flankScore : 0`
  - `Backstab = InAttackRange && IsBehindPlayer && AttackReady && HasAttackToken ? backstabScore : 0`

- [ ] **Step 1: Write the failing tests.** The defaults come from `new UtilityTuning()`.
  ```csharp
  // VanguardScorerTests
  [TestCase(0.10f, 15f, 0.5f)] [TestCase(-0.50f, 15f, 1.0f)] [TestCase(0f, 30f, 0.43333f)] [TestCase(0.10f, 60f, 0.2f)]
  public void Aggression(float def, float dmg, float expected) { /* delta 1e-4 */ }
  [Test] public void Aware_NotInRange_ChaseScalesWithAggression() { /* def -0.5 dmg 15 -> Chase 0.8, Attack 0 */ }
  [Test] public void InRange_WithToken_Attack09() { } [Test] public void InRange_NoToken_Attack0() { }
  [Test] public void MemoryOnly_Search05_Chase0() { } [Test] public void Idle_OnlyPatrol015() { }
  [Test] public void ShouldHold_MeleeLowAggression_True() { /* sword-like: IsMelee, def 0, dmg 30, cooldown 0 */ }
  [Test] public void ShouldHold_RangedPlayer_False() { } [Test] public void ShouldHold_PlayerOnCooldown_False() { }
  [Test] public void ShouldHold_LowDefensePlayer_False() { /* def -0.5 -> aggression 1.0 */ }
  // ShooterScorerTests
  [Test] public void Shoot_FullHp_07() { } [Test] public void Shoot_HalfHp_0525() { } [Test] public void Shoot_OutOfRange_0() { /* dist 13, range 12 */ }
  [Test] public void Cover_MeleeApproaching_085() { /* IsMelee, dist 6, approaching, cover valid, hp 1 */ }
  [Test] public void Cover_MeleeNotApproaching_FullHp_0() { }
  [Test] public void Cover_LowHp03_07() { } [Test] public void Cover_Fatigued_Halved() { /* 0.85 -> 0.425 */ }
  [Test] public void Cover_NoValidCover_0() { /* Review Focus 4: low hp, melee approaching, HasValidCover=false */ }
  [Test] public void Flee_PlayerWithin4_095() { }
  // FlankerScorerTests
  [Test] public void Aware_Flank06() { } [Test] public void Behind_InRange_Ready_Token_Backstab095() { } [Test] public void NotBehind_Backstab0() { }
  // UtilitySelectorTests
  [Test] public void Hysteresis_KeepsCurrent() { /* current Chase 0.5, Attack 0.55 -> Chase */ }
  [Test] public void ClearWinner_Switches() { /* Attack 0.65 -> Attack */ } [Test] public void AllZero_Patrol() { }
  // FlankMathTests (player at origin facing +Z)
  [Test] public void Side90() { /* side +1 -> (3,0,0); side -1 -> (-3,0,0) */ }
  [Test] public void Angle180_IsDirectlyBehind() { /* (0,0,-3) */ }
  [Test] public void ZeroForward_UsesWorldForward() { /* forward (0,0,0) side +1 angle 90 -> (3,0,0), no NaN */ }
  [Test] public void IsBehind() { /* (0,0,-2) true; (2,0,0) min 90 -> true; (0,0,2) false */ }
  // CoverSelectorTests
  [Test] public void PicksHiddenUnreservedShortest() { } [Test] public void SkipsReservedByOther() { }
  [Test] public void AllowsReservedBySelf() { } [Test] public void NoneHidden_MinusOne() { } [Test] public void InfinitePath_Skipped() { }
  // EnemyMemoryTests
  [Test] public void ForgetsAfterDuration() { /* Record t=0; HasMemory(7.9,8) true; (8.1,8) false; Forget() -> HasPosition false */ }
  // AttackTokenPoolTests
  [Test] public void MaxTwoHolders() { /* A,B true; C false; Release A -> C true; Request A twice while holding -> true, no extra slot */ }
  ```
- [ ] **Step 2: Compile and run all eight classes** (filter `Razef.Tests`, then check the names). Expected: FAIL.
- [ ] **Step 3: Implement** them following the scoring rules and interfaces above.
- [ ] **Step 4: Compile and run.** Expected: PASS.
- [ ] **Step 5: Commit** (if approved): `feat: utility scorers, selector, flank/cover math, memory, attack tokens`.

---

### Task 7: Health and damage

**Files:**
- Create: `Assets/_Game/Scripts/Combat/DamageInfo.cs` (contains `Team`), `Health.cs`, `IKnockbackReceiver.cs`
- Test: `Assets/_Game/Tests/EditMode/HealthTests.cs`

**Interfaces:**
- Consumes: `DamageMath` (Task 2).
- Produces (namespace `Razef.Combat`):
  - `enum Team { Player, Enemy }`
  - `struct DamageInfo { float Amount; Vector3 SourcePosition; GameObject Instigator; float Knockback; bool IsBackstab; }`
  - `interface IKnockbackReceiver { void ApplyKnockback(Vector3 direction, float force); }`
  - `class Health : MonoBehaviour`:
    - `Team team`
    - Properties: `float Max`, `float Current`, `float Percent`, `bool IsDead`, `bool Invulnerable { get; set; }`, `Func<float> DefenseProvider`
    - Events: `event Action<DamageInfo, float> Damaged`, `event Action<Health> Died`
    - `void Initialize(float max)` sets current to max.
    - `void SetMax(float max)` clamps current and never heals.
    - `float ApplyDamage(DamageInfo info)` returns the actual damage. It returns 0 while invulnerable or dead. `Died` fires once.
    - `void Heal(float amount)` is capped at Max and does nothing when dead.
    - `void HealPercentOfMax(float pct)`

- [ ] **Step 1: Write the failing tests.** Each test creates a `new GameObject().AddComponent<Health>()` and destroys it in `TearDown`.
  ```csharp
  [Test] public void ApplyDamage_UsesDefense() { /* provider -0.3, Amount 10 -> returns 13, Current 87 */ }
  [Test] public void Invulnerable_TakesNoDamage() { }
  [Test] public void Died_FiresOnce() { /* Initialize(10); hit 15 twice -> Died count 1, Current 0 */ }
  [Test] public void SetMax_Lower_ClampsCurrent() { /* 100 -> SetMax(70) -> 70 */ }
  [Test] public void SetMax_LowerAboveCurrent_KeepsCurrent() { /* current 20 -> SetMax(70) -> 20 (Bloodthirsty at low HP) */ }
  [Test] public void SetMax_Higher_DoesNotHeal() { /* 70/70 -> SetMax(100) -> 70/100 */ }
  [TestCase(50f, 80f)] [TestCase(90f, 100f)] public void HealPercentOfMax_30(float start, float expected) { }
  [Test] public void Heal_WhenDead_NoEffect() { }
  ```
- [ ] **Step 2: Run `Razef.Tests.HealthTests`.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Commit** (if approved): `feat: health component`.

---

### Task 8: Player movement, aim, dodge, camera, and the Sandbox scene

**Files:**
- Create: `Assets/_Game/Scripts/Player/PlayerInputReader.cs`, `AimMath.cs`, `PlayerController.cs`
- Create: `Assets/_Game/Scripts/Core/CameraFollow.cs`
- Create: `Assets/_Game/Editor/Builders/GreyboxMaterials.cs` with `static Material Get(string name, Color color)`. It creates or loads a URP Lit material at `Assets/_Game/Art/Materials/M_{name}.mat`.
- Create: `Assets/_Game/Editor/Builders/PrefabBuilder.cs` (menu `Razef/Build/Prefabs`) with `public static void BuildPlayer(bool overwrite)`. It writes `Assets/_Game/Prefabs/Player/Player.prefab`.
- Create: `Assets/_Game/Editor/Builders/SceneBuilder.cs` with `public static void BuildSandbox()`. It writes `Assets/_Game/Scenes/Sandbox.unity`: a 26×20 floor, 4 obstacle boxes on layer Obstacle, a directional light, the Player, and a camera with `CameraFollow`.
- Test: `Assets/_Game/Tests/EditMode/AimMathTests.cs`

**Interfaces:**
- Consumes: `Health` (Task 7), `Layers` (Task 1), `GameConfig.playerPrefab` (Task 5; this task sets it).
- Produces (namespace `Razef.Player`):
  - `class PlayerInputReader : MonoBehaviour`. Reads `InputSystem.actions` (`Player/*`) and exposes:
    - `Vector2 Move`, `Vector2 AimScreen`, `bool AttackHeld`
    - `bool DodgePressed`, `bool InteractPressed`, `bool ToggleDebugPressed`, `bool PausePressed` (each is `WasPressedThisFrame`)
  - `static bool AimMath.TryGetAimPoint(Ray ray, float groundY, out Vector3 point)` returns false when `|ray.direction.y| < 1e-4` or the hit is behind the ray origin.
  - `class PlayerController : MonoBehaviour` (requires `CharacterController`):
    - `float MoveSpeed { get; set; }`
    - `Vector3 Velocity`, `Vector3 AimPoint`, `Vector3 Forward`
    - `bool IsDodging`, `float DodgeCooldownRemaining`
    - Constants: `DodgeDistance = 4`, `DodgeDuration = 0.2`, `DodgeCooldown = 1.0`
    - Movement is world-relative (W = +Z). The player faces `AimPoint`, which only updates when `TryGetAimPoint` succeeds.
    - During a dodge, `Health.Invulnerable = true`. The dodge direction is the move input, or `Forward` when there's no input.
    - The player's y position stays at ground height.
  - `class Razef.Core.CameraFollow : MonoBehaviour`. Field `Transform target`; pitch 55°, distance 18, `SmoothDamp` time 0.15, updated in `LateUpdate`.
  - Player prefab:
    - Root on layer Player, with `CharacterController` (h 2, r 0.5), `Health` (team Player), `PlayerInputReader`, `PlayerController`.
    - A blue capsule child, plus a "nose" cube child at +Z 0.6.
    - A `Chest` transform at y 1.2, which perception targets.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void RayDown_HitsGround() { /* origin (0,10,0) dir (1,-1,0).normalized, groundY 0 -> true, point (10,0,0) ±1e-3 */ }
  [Test] public void ParallelRay_ReturnsFalse() { /* dir (1,0,0) -> false */ }
  [Test] public void UpwardRay_ReturnsFalse() { /* dir (0,1,0) from y 10 -> false */ }
  ```
- [ ] **Step 2: Run `Razef.Tests.AimMathTests`.** Expected: FAIL.
- [ ] **Step 3: Implement** the runtime scripts and builders. Run `BuildPlayer(true)` and `BuildSandbox()`, then assign `GameConfig.playerPrefab`.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Play-mode check.**
  - Open `Sandbox.unity` and enter Play.
  - Add a public `PlayerController.DebugDodge(Vector3 dir)` that starts a dodge in `dir`.
  - RunCommand 1: log the player position, then call `DebugDodge(Vector3.right)` and log `Health.Invulnerable`. Expected: `true`.
  - RunCommand 2 (a separate call, so frames pass in between): log the position again. Expected: x increased by 4 ±0.2, and `Invulnerable` is `false`.
  - Capture a camera screenshot showing the player in the room. Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: player movement, aim, dodge, camera, sandbox scene`.

---

### Task 9: Player combat, weapons and projectiles

**Files:**
- Create: `Assets/_Game/Scripts/Combat/HitMath.cs`, `WeaponAttackExecutor.cs` (contains `AttackRequest`), `Projectile.cs` (contains `ProjectileSpec`), `AttackFlash.cs`
- Create: `Assets/_Game/Scripts/Player/PlayerCombat.cs`
- Modify: `Assets/_Game/Editor/Builders/PrefabBuilder.cs`:
  - Add `BuildProjectiles(bool overwrite)`, which writes `Prefabs/Projectiles/PlayerProjectile.prefab` (blue sphere, 0.25) and `EnemyProjectile.prefab` (yellow sphere, 0.3) on layer Projectile, with no colliders.
  - Add `BuildTrainingDummy()`, which writes `Prefabs/Debug/TrainingDummy.prefab`: a capsule on layer Enemy with `Health` (team Enemy, max 1000).
  - Add `PlayerCombat` to the Player prefab.
- Test: `Assets/_Game/Tests/EditMode/HitMathTests.cs`

**Interfaces:**
- Consumes: `ComputedStats` (Task 2), `PlayerBuild` (Task 4), `Health`/`DamageInfo`/`IKnockbackReceiver` (Task 7), `PlayerController`/`PlayerInputReader` (Task 8).
- Produces:
  - `static bool HitMath.IsInArc(Vector3 origin, Vector3 forward, Vector3 target, float range, float arcDeg)`. Uses XZ, and the edges are inclusive.
  - `static bool HitMath.IsInPierceLine(Vector3 origin, Vector3 dir, Vector3 target, float length, float width)`
  - `struct AttackRequest { ComputedStats Stats; Vector3 Origin; Vector3 Direction; GameObject Instigator; Team Team; Projectile ProjectilePrefab; Action<float> OnDamageDealt; }`
  - `static void WeaponAttackExecutor.Execute(in AttackRequest r)`. Behavior per attack type:
    - `MeleeArc`: `OverlapSphere(origin, Range)` on the enemy mask, filtered by `IsInArc(ArcAngle)`.
    - `Pierce`: an overlap along the line, filtered by `IsInPierceLine(Range, PierceWidth)`.
    - `Radial`: `OverlapSphere(origin, AoERadius)`, with knockback `Knockback` away from the origin.
    - `Projectile`: spawns `ProjectileCount` projectiles spread evenly over `SpreadAngle` (a single projectile goes straight).
    - `MagicProjectile`: one projectile with `ExplosionRadius = AoERadius` and `HomingAngle`.
    - Each damaged `Health` of the opposite team receives `DamageInfo`. `OnDamageDealt(actual)` is called per hit, and `IKnockbackReceiver.ApplyKnockback` is called when `Knockback > 0`.
  - `struct ProjectileSpec { Team Team; float Damage, Speed, MaxDistance, ExplosionRadius, HomingAngle, Knockback, DamageMultiplier; GameObject Instigator; Action<float> OnDamageDealt; }`
  - `class Projectile : MonoBehaviour`:
    - `void Launch(Vector3 position, Vector3 direction, ProjectileSpec spec)`
    - Each frame it moves by `Speed*Time.deltaTime` using a `SphereCast` against the Obstacle mask and the opposite team's mask.
    - On hitting an obstacle it is destroyed. If `ExplosionRadius > 0`, it explodes on any hit or when its range runs out.
    - Homing: it turns toward the nearest opposite-team target inside `HomingAngle/2` of its heading, at up to 360°/s.
  - `class PlayerCombat : MonoBehaviour`:
    - `PlayerBuild Build`, `void Initialize(PlayerBuild build)`
    - `float AttackCooldownRemaining`, `bool TryAttack(Vector3 direction)` (public for debug and tests)
    - `PlayerSnapshot GetSnapshot()`, `event Action<float> DamageDealt`
    - On `Build.Changed`, it calls `Health.SetMax(Stats.MaxHP)`, sets `controller.MoveSpeed = Stats.MoveSpeed`, and sets `Health.DefenseProvider = () => Build.Stats.Defense`.
    - Attacks happen while `AttackHeld` is true and the player isn't dodging.
    - `MagicProjectile` waits `CastDelay` (scaled time) before firing.
    - Lifesteal: `Health.Heal(actual * Stats.Lifesteal)`.
  - `AttackFlash`: a transparent mesh in the weapon color shown for 0.1 s. It's a sector for an arc, a box for pierce, and a disc for radial.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  // origin (0,0,0), forward +Z
  [Test] public void Arc_Ahead_InRange_True() { /* (0,0,2), range 2.5, arc 90 */ }
  [Test] public void Arc_EdgeAngle_Inclusive() { /* (1,0,1) -> 45 deg, dist 1.41 -> true */ }
  [Test] public void Arc_TooFar_False() { /* (2,0,2) dist 2.83 */ } [Test] public void Arc_Behind_False() { /* (0,0,-1) */ }
  [Test] public void Pierce_OnLine_True() { /* (0,0,4) length 4.5 width 1 */ }
  [Test] public void Pierce_OutsideHalfWidth_False() { /* (0.6,0,2) */ } [Test] public void Pierce_BeyondLength_False() { /* (0,0,5) */ }
  ```
- [ ] **Step 2: Run `Razef.Tests.HitMathTests`.** Expected: FAIL.
- [ ] **Step 3: Implement** and rebuild the prefabs.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Play-mode check.** In the Sandbox, spawn 3 TrainingDummies at (0,0,2), (0,0,4) and (1.5,0,1.5). For each weapon id, run `player.Build.Equip(w)` and `TryAttack(Vector3.forward)`, wait for frames (projectiles need time), and log the HP lost per dummy.
  - Expected:
    - Sword hits only the dummy at (0,0,2), for 15.
    - Spear hits the dummies at (0,0,2) and (0,0,4), for 18 each.
    - Hammer hits every dummy within 3.5.
    - Bow and staff hit the first dummy in line. Staff splash also damages dummies within 2.5.
  - Then equip `bloodthirsty` on the sword, damage the player by 30, and attack. Expected: the player heals 0.75 (5% of 15).
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: player combat, five attack types, projectiles, lifesteal`.

---

### Task 10: Level components and greybox level prefabs

**Files:**
- Create: `Assets/_Game/Scripts/Levels/LevelRoot.cs`, `Door.cs`, `Altar.cs`, `CoverPoint.cs`
- Create: `Assets/_Game/Editor/Builders/LevelPrefabBuilder.cs` (menu `Razef/Build/Levels`) with `public static void BuildAll(bool overwrite)`. It writes `Assets/_Game/Prefabs/Levels/Level_0_SafeRoom.prefab` and `Level_1.prefab` … `Level_5.prefab`, then assigns each `LevelDefinition.prefab`.
- Test: `Assets/_Game/Tests/EditMode/LevelPrefabTests.cs`

**Interfaces:**
- Consumes: `LevelDefinition` (Task 5), `GreyboxMaterials` (Task 8), `PlayerInputReader` (Task 8).
- Produces (namespace `Razef.Levels`):
  - `class LevelRoot : MonoBehaviour`:
    - Fields: `Transform playerSpawn`, `Transform[] enemySpawns`, `Transform altarPoint`, `Door exitDoor`, `Altar altar`, `Transform[] patrolPoints`, `NavMeshSurface navSurface`
    - `CoverPoint[] CoverPoints` (collected in `Awake` and in `OnValidate`)
    - `void BuildNavMesh()`
  - `class Door : MonoBehaviour`:
    - `bool IsOpen`, `void Open()`, `void Close()`
    - The panel slides with `Vector3.Lerp` over 0.6 s.
    - `event Action PlayerPassed` fires when the player enters the trigger volume just outside the doorway while the door is open.
  - `class Altar : MonoBehaviour`:
    - `void Bind(PlayerInputReader input, Transform player)`, `void SetAvailable(bool)` (shows or hides it)
    - `bool PlayerInRange` (distance ≤ 2.5), `event Action Interacted` (`InteractPressed` while in range and available)
    - A gold cylinder with a looping upward `ParticleSystem`.
  - `class CoverPoint : MonoBehaviour`:
    - `object ReservedBy`
    - `bool IsHiddenFrom(Vector3 playerChest)` uses `Physics.Linecast(playerChest, transform.position + Vector3.up*1f, Obstacle mask)`.
- Layout rules (spec §6):
  - The room interior is 26×20 (x −13..13, z −10..10), with walls 3 high and 1 thick on layer Obstacle.
  - Player spawn is at (0,0,−8). The exit door is in the north wall at (0,0,10), 3 wide.
  - The Altar point is at (0,0,−5). In the Safe Room it's at (0,0,0).
  - Obstacles are brown boxes 2 high on layer Obstacle with a `NavMeshModifier` (area Not Walkable). Their themes follow spec §6:
    - L1: 2 boxes.
    - L2: 4 pillars around the centre.
    - L3: ≥6 partition walls.
    - L4: a mirror-symmetric simple maze.
    - L5: two long corridor walls with gaps, plus ≥6 pillars.
  - Enemy spawns are in the north half (z ≥ 3). Spawn count ≥ `TotalEnemies`.
  - Every obstacle side ≥ 1.5 long gets a CoverPoint 1.2 units off its face, at ground level.
  - Each level has ≥4 patrol points.
  - `NavMeshSurface` uses `collectObjects = Children` and `useGeometry = PhysicsColliders`.
  - The Safe Room has no enemy spawns, and its door starts open.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
  public void Prefab_IsComplete(int n) { /* def.prefab != null; LevelRoot has playerSpawn, exitDoor, altar, altarPoint, navSurface;
                                            enemySpawns.Length >= def.TotalEnemies; patrolPoints.Length >= 4 (n>0) */ }
  [Test] public void ShooterLevels_HaveEnoughCover() { /* for n in 1..5: CoverPoints.Length >= max(4, 2 * shooters) */ }
  [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
  public void NavMesh_ConnectsPlayerSpawnToEnemySpawnsAndDoor(int n) {
      // Instantiate prefab, BuildNavMesh(); for each enemySpawn and exitDoor position (moved 1.5 inward):
      // NavMesh.SamplePosition(p, out _, 1f) true and NavMesh.CalculatePath(spawn, p) status PathComplete.
      // TearDown: navSurface.RemoveData(); DestroyImmediate(instance).
  }
  ```
- [ ] **Step 2: Run `Razef.Tests.LevelPrefabTests`.** Expected: FAIL.
- [ ] **Step 3: Implement** the components and `LevelPrefabBuilder.BuildAll(true)`, then run it.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Visual check.** Instantiate each level prefab in the Sandbox (one at a time). Use `Unity_SceneView_Capture2DScene` or a top-down camera capture, and check that each layout matches its theme. Remove the instance afterwards.
- [ ] **Step 6: Commit** (if approved): `feat: level components and greybox level prefabs`.

---

### Task 11: Enemy core, Vanguard, and EnemySquad

**Files:**
- Create: `Assets/_Game/Scripts/AI/EnemyPerception.cs`, `EnemyMotor.cs`, `EnemyAttack.cs`, `EnemyBrain.cs`, `EnemySquad.cs`
- Create: `Assets/_Game/Scripts/AI/States/EnemyState.cs`, `PatrolState.cs`, `SearchState.cs`, `ChaseState.cs`, `MeleeAttackState.cs`
- Modify: `Assets/_Game/Editor/Builders/PrefabBuilder.cs`. Add `BuildEnemies(bool overwrite)`, which writes `Prefabs/Enemies/Enemy_{Vanguard,VanguardElite,Shooter,Flanker}.prefab` and assigns `EnemyDefinition.prefab`. All four use the same component stack. Body colour and scale come from the definition: Vanguard red, Elite dark red at 1.3, Shooter yellow, Flanker purple at 0.8.
- Create: `Assets/_Game/Editor/Builders/SceneBuilder.cs` → add `BuildAISandbox(int levelNumber)`. It opens the Sandbox, places the level prefab, and spawns that level's enemies through an `EnemySquad`. It's for manual checks only and isn't saved.

**Interfaces:**
- Consumes:
  - Task 5: `EnemyDefinition`, `UtilityTuning`
  - Task 6: all of `Razef.AI` utility
  - Task 7: `Health`, `IKnockbackReceiver`
  - Task 9: `PlayerCombat.GetSnapshot()`, `Projectile`
  - Task 10: `LevelRoot`, `CoverPoint`
- Produces (namespace `Razef.AI`):
  - `class EnemyPerception : MonoBehaviour`:
    - `Transform eye` (at y 1.6)
    - `void Configure(float fovDeg, float viewDistance)`
    - `bool Evaluate(Vector3 playerChest)` sets `CanSeePlayer`. The player must be within the view distance and the flat angle ≤ fov/2, and a `Raycast` against Obstacle|Player must hit the Player first.
    - `bool CanSeePlayer`, `float FovDeg`, `float ViewDistance`
    - `void NotifyDamaged(float time)`, `bool ForcedAware(float now)` (true for 1 s after being damaged)
  - `class EnemyMotor : MonoBehaviour, IKnockbackReceiver` (requires `NavMeshAgent`):
    - `void Configure(float speed)`
    - `bool MoveTo(Vector3 target)` returns false when `NavMesh.SamplePosition(target, 1.5f)` fails, and then doesn't change the destination.
    - `void Stop()`, `bool HasArrived(float tolerance = 0.3f)`, `void Face(Vector3 point)`, `Vector3[] PathCorners`
    - Knockback: `agent.Move` over 0.15 s. Each step is clamped with `NavMesh.Raycast` so the enemy never leaves the mesh.
  - `class EnemyAttack : MonoBehaviour`:
    - `bool IsBusy`
    - `void StartMelee(float windup, float range, float damage, float multiplier, bool backstab)` flashes the body white during the windup. It then hits if the player is within `range + 0.5` and inside a 120° front cone.
    - `void FireProjectile(Vector3 targetPoint, float damage, float speed, float range)`
  - `class EnemySquad : MonoBehaviour`:
    - `void Register(EnemyBrain b)`, `void Unregister(EnemyBrain b)`, `int AliveCount`
    - `event Action<EnemyBrain> EnemyDied`, `event Action AllDead`
    - `void ReportSighting(Vector3 pos, float time)`, `bool TryGetRecentSighting(float now, float window, out Vector3 pos)`
    - `AttackTokenPool Tokens` (max 2)
    - `int FlankSide(EnemyBrain b)` (Task 13), `int ReserveCover(EnemyBrain b, Vector3 playerChest)` (Task 12)
  - `class EnemyBrain : MonoBehaviour`:
    - `void Initialize(EnemyDefinition def, EnemySquad squad, LevelRoot level, PlayerCombat player)`
    - `EnemyDefinition Definition`, `ActionId CurrentAction`, `ActionScores Scores`, `string StateLabel`, `string TargetLabel`
    - `EnemyPerception Perception`, `EnemyMotor Motor`, `EnemyMemory Memory`, `UtilityContext LastContext`
    - Every 0.2 s (`Time.time`) it builds a `UtilityContext`:
      - `IsAware` = `CanSeePlayer`, or `ForcedAware`, or the squad has a sighting within `squadShareWindow`.
      - Memory is recorded when the enemy can see the player, or from the squad sighting.
      - `PlayerApproaching` = the dot of the player velocity with (enemy − player) is > 0.5.
    - It then scores through the archetype's scorer, picks with `UtilitySelector`, and switches state on change.
    - Each frame it calls `state.Tick(Time.deltaTime)`.
    - On `Health.Damaged` it calls `Perception.NotifyDamaged(Time.time)`, `Memory.Record(player position)` and `Motor.Face(player)` (spec §7.2: being hit makes the enemy aware and turn).
    - On `Health.Died` it releases its token and cover, unregisters, and is destroyed after 0.1 s.
    - `static IUtilityScorer CreateScorer(EnemyArchetype a)` returns `VanguardScorer`, `ShooterScorer` or `FlankerScorer`.
  - `abstract class EnemyState`:
    - `protected EnemyBrain Brain`
    - `virtual void Enter()`, `virtual void Tick(float dt)`, `virtual void Exit()`
    - `abstract string Label`, `abstract string Target`
  - Labels and targets:
    - `PatrolState` "PATROL"/"Patrol"
    - `SearchState` "SEARCH"/"Last Known Pos". It moves to `LastKnownPosition`, looks around for 1.5 s, then calls `Memory.Forget()`.
    - `ChaseState` "CHASE" or "CHASE (HOLD)"/"Player". When `VanguardScorer.ShouldHold`, it holds at the player's `Reach + holdExtraDistance`.
    - `MeleeAttackState` "ATTACK"/"Player". It requests a token on Enter and releases it on Exit. It faces the player and calls `StartMelee(def.windup, def.attackRange, def.damage, 1, false)` when the cooldown is ready.

- [ ] **Step 1: Write the failing test.** Add `Assets/_Game/Tests/EditMode/EnemyPrefabTests.cs`:
  ```csharp
  [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")]
  public void EnemyPrefab_HasModuleStack(string id) { /* def.prefab has Health(team Enemy), NavMeshAgent, EnemyPerception(eye set), EnemyMotor, EnemyAttack, EnemyBrain; layer Enemy */ }
  [Test] public void CreateScorer_MatchesArchetype() { /* Vanguard->VanguardScorer, Shooter->ShooterScorer, Flanker->FlankerScorer */ }
  ```
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** the core, the Vanguard states and the squad. Run `BuildEnemies(true)`.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Play-mode check** in `BuildAISandbox(1)` (3 Vanguards). Log each enemy's `StateLabel` and `Scores` through RunCommand at these moments:
  - (a) The player is hidden behind a box: Vanguards are in `PATROL`.
  - (b) The player is teleported into one Vanguard's view: all three become aware (squad share), and at most 2 are ever in `ATTACK` at the same time.
  - (c) The player wields the hammer (Def +20%, Dmg 30): a Vanguard outside melee shows `CHASE (HOLD)`.
  - (d) The player equips `berserker_smash`: the next log shows `CHASE`, not HOLD.
  - (e) The player is teleported behind a wall: the Vanguards switch to `SEARCH` and walk to the last known position, then return to `PATROL` after about 8 s.
  - (f) The player is hit by the hammer's knockback toward a wall: no NaN, and the Vanguard stays on the NavMesh.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: enemy modules, Vanguard states, squad coordination`.

---

### Task 12: Shooter and cover

**Files:**
- Create: `Assets/_Game/Scripts/AI/States/ShootState.cs`, `TakeCoverState.cs`, `FleeState.cs`
- Create: `Assets/_Game/Scripts/AI/CoverFatigueTracker.cs`
- Modify: `Assets/_Game/Scripts/AI/EnemySquad.cs` (`ReserveCover`), `EnemyBrain.cs` (`HasValidCover`, plus `CoverFatigued` through the tracker)
- Test: `Assets/_Game/Tests/EditMode/CoverFatigueTrackerTests.cs`

**Interfaces:**
- Consumes: Task 11 (all), `CoverSelector` (Task 6), `CoverPoint.IsHiddenFrom` (Task 10).
- Produces:
  - `int EnemySquad.ReserveCover(EnemyBrain b, Vector3 playerChest)` runs `CoverSelector.Select` over `level.CoverPoints`. `isHidden` is `IsHiddenFrom(playerChest)`, and `pathLength` is the NavMesh path length from the enemy (infinite when the path is incomplete). It sets `ReservedBy = b`, releases b's previous cover, and returns the index or −1.
  - `EnemyBrain` sets `HasValidCover` from a dry-run `CoverSelector.Select` on each decision tick.
  - `class CoverFatigueTracker`:
    - `CoverFatigueTracker(float safeDuration, float peekDuration)`
    - `void Update(bool inCover, float now)`, `bool Fatigued`
    - Fatigued becomes true once the enemy has been continuously in cover for ≥ `safeDuration`. It stays true until `peekDuration` seconds after leaving cover.
    - The brain feeds it `inCover = CurrentAction == TakeCover && Motor.HasArrived()`.
  - State labels: `ShootState` "SHOOT"/"Player". It faces the player and fires a projectile (speed `def.projectileSpeed`) every `attackCooldown` while it has LOS. When the player is closer than 8 (the ideal 8–12 band from spec §7.3), it backs off toward 10 if the NavMesh allows; otherwise it holds and keeps shooting.
  - `TakeCoverState` "TAKE COVER"/"Cover". It reserves cover on Enter and moves there, re-selecting if the cover becomes exposed.
  - `FleeState` "FLEE"/"Player". It moves to the point `6` away from the player, sampled on the NavMesh. If the sample fails, it tries ±45° and then ±90°. If all fail, it stays put and `Flee` falls through to the next action on the next tick.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  // new CoverFatigueTracker(2.5f, 2.0f); feed Update(inCover, t)
  [Test] public void NotFatigued_Before2_5s() { /* in cover t=0..2.4 -> false */ }
  [Test] public void Fatigued_At2_5s() { /* in cover t=0..2.5 -> true */ }
  [Test] public void StaysFatigued_2sAfterLeaving() { /* in 0..3.0, out at 3.0; t=4.9 true; t=5.1 false */ }
  [Test] public void ShortStint_NeverFatigued() { /* in 0..1, out 1..2, in 2..3 -> false throughout */ }
  ```
- [ ] **Step 2: Run `Razef.Tests.CoverFatigueTrackerTests`.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Play-mode check** in `BuildAISandbox(3)` (1 Vanguard, 3 Shooters):
  - (a) With the player in the open holding the bow, Shooters show `SHOOT` at 8–12 range, and projectiles fly.
  - (b) Equip the sword and move the player toward a Shooter: it shows `TAKE COVER` and moves to a cover point that's hidden from the player. Verify with `CoverPoint.IsHiddenFrom` = true. No two Shooters reserve the same cover.
  - (c) Teleport the player within 3: `FLEE`.
  - (d) Hold for 3 s in cover: the Shooter peeks out (`SHOOT`) and later returns to cover.
  - (e) Move every CoverPoint far away or make them all exposed: `TakeCover` is 0 and the Shooter keeps shooting or fleeing. It never freezes.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: Shooter states with cover selection, flee, peek`.

---

### Task 13: Flanker and flank slots

**Files:**
- Create: `Assets/_Game/Scripts/AI/States/FlankState.cs`, `BackstabState.cs`
- Create: `Assets/_Game/Scripts/AI/FlankSlotAllocator.cs`
- Modify: `Assets/_Game/Scripts/AI/EnemySquad.cs` (`FlankSide`), `EnemyBrain.cs` (`IsBehindPlayer`, `AttackReady` for the Flanker)
- Test: `Assets/_Game/Tests/EditMode/FlankSlotAllocatorTests.cs`

**Interfaces:**
- Consumes: `FlankMath` (Task 6), Task 11.
- Produces:
  - `class FlankSlotAllocator`:
    - `int Assign(object who)` is idempotent per holder. It gives +1 when the right side has fewer holders than the left, else −1, so the first holder gets +1.
    - `void Release(object who)`
  - `int EnemySquad.FlankSide(EnemyBrain b)` delegates to the squad's allocator. Only Flankers call it, and the brain calls `Release` on death.
  - `FlankState` "FLANK"/"Flank Point":
    - Every 0.5 s it moves to `FlankPoint(player.Position, player.Forward, side, tuning.flankAngle, tuning.flankRadius)`.
    - If `MoveTo` fails, it retries with angle 90 and then radius 2.5. If those fail too, it moves directly to 2 units from the player on its side.
  - `BackstabState` "BACKSTAB"/"Player":
    - It requests a token, then calls `StartMelee(def.windup, def.attackRange, def.damage, tuning.backstabMultiplier, true)`.
    - Afterwards it flips its stored angle offset (+20° or −20°) so the next approach comes from a new angle. Then it exits, which releases the token.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void Alternates() { /* Assign(a)=+1, Assign(b)=-1, Assign(c)=+1 */ }
  [Test] public void Idempotent() { /* Assign(a) twice -> +1 both, Assign(b) -> -1 */ }
  [Test] public void Release_FreesSide() { /* a=+1, b=-1; Release(a); Assign(c) -> +1 */ }
  ```
- [ ] **Step 2: Run `Razef.Tests.FlankSlotAllocatorTests`.** Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Play-mode check** in `BuildAISandbox(4)` (2 Vanguards, 1 Shooter, 2 Flankers). Log over about 5 s of player idling while facing +Z:
  - (a) The Flankers' paths never point straight at the player. Their destinations are at ≥ 90° from player forward.
  - (b) The two Flankers sit on opposite sides.
  - (c) When one reaches the back and the player has been damaged, the Damaged event shows `IsBackstab` true and the amount is 12 × 1.5 × (1 − Def).
  - (d) At most 2 melee enemies ever hold tokens at once.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: Flanker flanking/backstab, squad flank slots`.

---

### Task 14: Game flow, GameManager, LevelManager, Game scene

**Files:**
- Create: `Assets/_Game/Scripts/Core/GameFlow.cs` (contains `RunPhase`), `GameManager.cs`, `LevelManager.cs`, `RunSummary.cs`
- Modify: `Assets/_Game/Editor/Builders/SceneBuilder.cs`. Add `BuildGameScene()`, which writes `Assets/_Game/Scenes/Game.unity` containing:
  - a light,
  - a camera with `CameraFollow`,
  - an `EventSystem` with `InputSystemUIInputModule`,
  - a `GameManager` with `GameConfig`,
  - a `LevelManager`,
  - a `Level` container transform.
  It also sets Build Settings to only `Game.unity`.
- Test: `Assets/_Game/Tests/EditMode/GameFlowTests.cs`

**Interfaces:**
- Consumes: everything above. `GameConfig` (Task 5), `ChoiceGenerator`/`PlayerBuild` (Task 4), `LevelRoot`/`Door`/`Altar` (Task 10), `EnemySquad`/`EnemyBrain` (Task 11), `PlayerCombat` (Task 9).
- Produces (namespace `Razef.Core`):
  - `enum RunPhase { SafeRoom, Combat, Cleared, Choosing, Victory, GameOver }`
  - `class GameFlow`:
    - `const int FinalLevel = 5`
    - Properties: `RunPhase Phase`, `int LevelIndex`, `bool ChoiceMade`, `bool SafeRoomPicked`, `bool DoorShouldBeOpen`, `bool AltarAvailable`, `bool IsTerminal`
    - `event Action<RunPhase, RunPhase> PhaseChanged` (from, to)
    - `void Reset()` sets SafeRoom, level 0.
    - `bool OnDoorPassed()`: from SafeRoom, or from Cleared with ChoiceMade, it increments LevelIndex, enters Combat and returns true (meaning "load level"). Otherwise it returns false.
    - `void OnAllEnemiesDead()`: Combat → Victory if `LevelIndex == FinalLevel`, else Cleared (ChoiceMade=false).
    - `void OnAltarInteracted()`: only when `AltarAvailable`, it enters Choosing.
    - `void OnChoiceMade()`: Choosing → back to SafeRoom (SafeRoomPicked=true) if LevelIndex == 0, else Cleared (ChoiceMade=true).
    - `void OnPlayerDied()`: any non-terminal phase → GameOver.
    - Every method is ignored once `IsTerminal`.
    - `DoorShouldBeOpen = Phase == SafeRoom || (Phase == Cleared && ChoiceMade)`
    - `AltarAvailable = (Phase == SafeRoom && !SafeRoomPicked) || (Phase == Cleared && !ChoiceMade)`
  - `class LevelManager : MonoBehaviour`:
    - `LevelRoot Current`, `EnemySquad Squad`
    - `void Load(LevelDefinition def, Transform player)`. It destroys the previous level and any `Projectile` instances, instantiates the prefab, calls `BuildNavMesh()`, teleports the player to `playerSpawn` (disabling the `CharacterController` during the move), and spawns `def.enemies` across `enemySpawns` with `EnemyBrain.Initialize`.
  - `struct RunSummary { float PlayTime; int Kills; string WeaponName; string[] BuffNames; bool BareHandRun; bool Victory; }`
  - `class GameManager : MonoBehaviour`:
    - `GameConfig config`
    - `GameFlow Flow`, `PlayerBuild Build`, `PlayerCombat Player`
    - `struct ChoiceRequest { string Title; string Threat; IReadOnlyList<ChoiceOption> Options; }` (in `RunSummary.cs`)
    - `event Action<ChoiceRequest> ChoiceRequested`, `event Action<RunSummary> RunEnded`
    - `void SubmitChoice(ChoiceOption o)`, `void Restart()` (reloads the `Game` scene), `RunSummary BuildSummary()`
    - `void DebugKillAllEnemies()` and `void DebugInteractAltar()` (public, for MCP checks)
    - `Awake` sets `Time.timeScale = 1`, creates the player from `config.playerPrefab`, a fresh `PlayerBuild(config.fists)` and `GameFlow`, and loads level 0.
    - On `PhaseChanged`:
      - Combat → `Load(levels[LevelIndex])`, close the door, subscribe `Squad.AllDead → Flow.OnAllEnemiesDead`, count kills on `EnemyDied`.
      - Combat → Cleared → `HealPercentOfMax(config.clearHealPercent)` and `altar.SetAvailable(true)`.
      - Choosing → raise `ChoiceRequested`. Use `ForSafeRoom` on level 0, else `ForMathGate`. The threat text is `ThreatEstimate.Format(levels[LevelIndex+1])`, and it's empty on level 0.
      - Victory/GameOver → `RunEnded(BuildSummary())`.
    - The door is open or closed from `DoorShouldBeOpen`. The altar's availability comes from `AltarAvailable`.
    - Player `Health.Died` → `Flow.OnPlayerDied`. `BareHandRun = Victory && !Build.EverArmed`.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void HappyPath_ReachesVictoryAfterLevel5() {
      // Reset; OnAltarInteracted; OnChoiceMade (safe room pick); OnDoorPassed -> L1 Combat
      // repeat for L1..L4: OnAllEnemiesDead -> Cleared; OnAltarInteracted -> Choosing; OnChoiceMade -> Cleared; OnDoorPassed -> next
      // L5: OnAllEnemiesDead -> Victory
  }
  [Test] public void SafeRoom_SkipPick_GoesToLevel1() { /* Reset; OnDoorPassed() true; Phase Combat; LevelIndex 1 */ }
  [Test] public void Door_InCombat_Ignored() { /* returns false, still Combat */ }
  [Test] public void Door_ClearedBeforeChoice_Ignored() { }
  [Test] public void Altar_AfterChoice_NotAvailable() { }
  [Test] public void Death_ThenAllDeadSameFrame_IsGameOver() { /* Review Focus 2: Combat; OnPlayerDied; OnAllEnemiesDead -> GameOver, no PhaseChanged to Cleared */ }
  [Test] public void AllDead_ThenDeath_IsGameOver() { /* Combat L3; OnAllEnemiesDead -> Cleared; OnPlayerDied -> GameOver */ }
  [Test] public void Reset_ReturnsToSafeRoom() { /* after GameOver; Reset -> SafeRoom, LevelIndex 0, !IsTerminal */ }
  ```
- [ ] **Step 2: Run `Razef.Tests.GameFlowTests`.** Expected: FAIL.
- [ ] **Step 3: Implement** `GameFlow`, then `LevelManager`, `GameManager` and `RunSummary`. Run `BuildGameScene()`. A UI isn't needed yet: log `ChoiceRequested` and `RunEnded`.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Play-mode check** in `Game.unity`. Drive it through RunCommand:
  - `DebugInteractAltar` → the log shows 3 weapon options. Then `SubmitChoice(options[0])`.
  - Teleport the player into the door trigger → Level 1 loads with 3 Vanguards and the door closed.
  - `DebugKillAllEnemies` → the HP log shows +30% (capped at max), and the altar becomes available.
  - `DebugInteractAltar` → the log shows the next level's threat, `Threat Level: 2 Melee, 1 Ranged (2 Vanguard, 1 Shooter)`, plus 4 options.
  - Repeat through L5 → `RunEnded` with `Victory` true.
  - Then `Restart()` and enter Play again → `Time.timeScale == 1`, the phase is SafeRoom, and no duplicate handler logs appear.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: game flow, level loading, Game scene`.

---

### Task 15: UI (HUD, choice panel, end screen, pause, prompt)

**Files:**
- Create: `Assets/_Game/Scripts/UI/HUDView.cs`, `ChoicePanelView.cs`, `ChoiceCardView.cs`, `EndScreenView.cs`, `PauseMenuView.cs`, `InteractPromptView.cs`, `GameUI.cs`
- Create: `Assets/_Game/Editor/Builders/UIBuilder.cs` (menu `Razef/Build/UI`) with `public static void BuildGameUI(bool overwrite)`. It writes `Assets/_Game/Prefabs/UI/GameUI.prefab` (Canvas Screen Space Overlay, `CanvasScaler` 1920×1080, match 0.5) and sets `GameConfig.uiPrefab`.
- Modify: `GameManager.cs`. Instantiate `config.uiPrefab` and call `GameUI.Bind(this)`.

**Interfaces:**
- Consumes: `GameManager` events and methods (Task 14), `StatPreview` and `ChoiceGenerator.Preview` (Task 4), `Health`, `PlayerCombat`, `PlayerController` (Tasks 7–9), `LevelManager.Squad` (Task 14).
- Produces:
  - `GameUI.Bind(GameManager gm)` wires all the views.
  - `HUDView` shows:
    - a red HP bar and the text `{Current:0}/{Max:0}`,
    - the weapon name on a swatch in the weapon colour,
    - one line per buff: `{displayName}`,
    - a dodge cooldown fill,
    - `Level {n}/5` (`Safe Room` on level 0),
    - `Musuh: {AliveCount}` (hidden outside Combat).
  - `ChoicePanelView.Show(ChoiceRequest req, PlayerBuild build, Action<ChoiceOption> onPick)`:
    - It sets `Time.timeScale = 0`. `GameManager` sets `req.Title` to `Pilih Senjata Awal` (level 0) or `MathGate — Altar Grimoire`.
    - Each card shows its index key `[1]`–`[4]`, the name, the kind label (`Senjata Baru` / `Buff`), and the benefit text, plus the trade-off text in red for buffs.
    - It also lists the `StatPreview.Diff(build.Stats, ChoiceGenerator.Preview(build, o))` lines as `{Label} {Before} → {After}`, coloured red when `IsWorse` and green otherwise.
    - The `KeepUnarmed` option is a separate button, `Tetap Tangan Kosong`, below the cards.
    - Keys 1–4 come from `Keyboard.current.digitNKey.wasPressedThisFrame`. Clicking works too.
    - When a choice is picked, it calls `onPick`, sets `Time.timeScale = 1` and hides itself.
  - `EndScreenView.Show(RunSummary s)` shows:
    - `VICTORY` or `GAME OVER`,
    - `Waktu: mm:ss`, `Kill: n`, `Build: {weapon} + {buffs joined ", "}`,
    - a `Razef Bare-Hand Run!` banner when `s.BareHandRun`,
    - a `Main Lagi` button → `gm.Restart()`.
    It sets `Time.timeScale = 0`.
  - `PauseMenuView` toggles on `PausePressed` only when the choice panel and end screen are hidden. It sets `timeScale` to 0 or 1, and has the buttons `Lanjut` / `Ulang` / `Keluar`. Keluar calls `Application.Quit`, and in the Editor stops Play.
  - `InteractPromptView` shows `[E] Altar Grimoire` while `altar.PlayerInRange && AltarAvailable`.

- [ ] **Step 1: Write the failing test.** Add `Assets/_Game/Tests/EditMode/UIPrefabTests.cs` with `GameUIPrefab_HasAllViews()`. It loads `GameConfig.uiPrefab` and asserts that the `GameUI`, `HUDView`, `ChoicePanelView` (with 4 `ChoiceCardView` + a keep-unarmed button), `EndScreenView`, `PauseMenuView` and `InteractPromptView` components exist.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement** and run `BuildGameUI(true)`.
- [ ] **Step 4: Run.** Expected: PASS.
- [ ] **Step 5: Play-mode check** (covers Review Focus 1):
  - Trigger the safe-room choice. Assert `Time.timeScale == 0` and capture a screenshot: 3 cards with stat previews.
  - Read a Vanguard's position in a later level, open the MathGate panel, and read it again a few frames later. Expected: unchanged.
  - Simulate pressing `Esc` by calling `PauseMenuView.Toggle()`, which is guarded. Expected: nothing opens while the choice panel is visible.
  - Pick via `ChoicePanelView.DebugPick(1)` (it simulates key 2). Assert `Time.timeScale == 1`.
  - Equip the hammer and capture a MathGate screenshot: the trade-off text and the worse stats are red.
  - Force Game Over and Victory-unarmed to show the end screens and the banner.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: HUD, MathGate/Safe Room choice panel, end screen, pause menu`.

---

### Task 16: AI Debug Mode (F1)

**Files:**
- Create: `Assets/_Game/Scripts/DebugTools/AIDebugMode.cs`, `EnemyDebugView.cs`, `CoverPointDebugView.cs`, `UtilityDebugFormat.cs`
- Modify: `PrefabBuilder.BuildEnemies`: add an `EnemyDebugView`, 3 `LineRenderer` children, and a `TextMeshPro` child at y 2.6. Modify `LevelPrefabBuilder`: add a `CoverPointDebugView` (small sphere) to every CoverPoint. Modify `GameManager`: `ToggleDebugPressed → AIDebugMode.Toggle()`, which also works while paused.
- Test: `Assets/_Game/Tests/EditMode/AIDebugTests.cs`

**Interfaces:**
- Consumes: `EnemyBrain` debug surface (Task 11), `CoverPoint` (Task 10), `ActionScores` (Task 6).
- Produces (namespace `Razef.DebugTools`):
  - `static class AIDebugMode`:
    - `bool Enabled`, `event Action<bool> Changed`, `void Toggle()`, `void Set(bool)`
    - `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)] static void ResetStatics()` sets `Enabled = false` and `Changed = null`.
  - `static string UtilityDebugFormat.FormatScores(ActionScores s, int top)`:
    - It sorts by score, highest first, and keeps the top `top`.
    - Each entry is `"{name} {score:0.00}"` (invariant culture), and entries are joined by `" · "`.
    - Names: Patrol, Search, Chase, Attack, Shoot, `Cover` (TakeCover), Flee, `Flank` (FlankPosition), Backstab.
  - `static string UtilityDebugFormat.FormatPanel(string state, string target, ActionScores s)` returns `"State: {state}\nTarget: {target}\n{FormatScores(s, 3)}"`.
  - `EnemyDebugView` is active only while `Enabled`. Each `LateUpdate` it draws:
    - the FOV outline: a 16-segment arc at `ViewDistance` plus 2 edges, yellow, width 0.05, at y 0.1,
    - the LOS line: red, from the eye to the player chest, only while `CanSeePlayer`,
    - the path line: cyan, from `Motor.PathCorners`.
    It also billboards the text toward `Camera.main`, using `FormatPanel(brain.StateLabel, brain.TargetLabel, brain.Scores)`. `OnDrawGizmosSelected` draws the same FOV.
  - `CoverPointDebugView` is visible only while `Enabled`. It's green when `IsHiddenFrom(player chest)` and red otherwise, re-evaluated every 0.2 s.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void FormatScores_TopThree_Sorted() {
      // Flee .9, TakeCover .75, Shoot .2, Patrol .15 -> "Flee 0.90 · Cover 0.75 · Shoot 0.20"
  }
  [Test] public void FormatPanel_Layout() { /* "State: TAKE COVER\nTarget: Last Known Pos\nFlee 0.90 · Cover 0.75 · Shoot 0.20" */ }
  [Test] public void ResetStatics_DisablesAndClearsSubscribers() { /* Review Focus 3: Set(true); Changed += h; ResetStatics(); Enabled false; Toggle() -> h not called */ }
  ```
  `ResetStatics` is `internal`. Add `[assembly: InternalsVisibleTo("Razef.Tests.EditMode")]` to `Razef.Runtime`.
- [ ] **Step 2: Run `Razef.Tests.AIDebugTests`.** Expected: FAIL.
- [ ] **Step 3: Implement** and rebuild the enemy and level prefabs (`overwrite: true`).
- [ ] **Step 4: Run all tests (`""`).** Expected: `RESULT: PASS`.
- [ ] **Step 5: Play-mode check.**
  - In Level 3 with debug on (`AIDebugMode.Set(true)` via RunCommand), capture a screenshot. It should show the yellow FOV cones, a red LOS line for an enemy seeing the player, cyan paths, floating text with State/Target/scores, and green/red cover markers.
  - Toggle it off and capture again: everything is hidden.
  - Exit Play and enter it again: debug starts off.
  - Check the Console: no errors.
- [ ] **Step 6: Commit** (if approved): `feat: F1 AI debug mode (FOV, LOS, path, utility text, cover markers)`.

---

### Task 17: Full-loop verification, builds, and docs

**Files:**
- Modify: `docs/razef-design.md`. Set **Status** to "prototype selesai", add a "Cara main & debug" section (controls, the F1 legend with what each colour means), add a "Cara build & tes" section (menu `Razef/Build/*`, `Razef/Run EditMode Tests`), and add a changelog entry. Write it in Indonesian.
- Modify: `CLAUDE.md`. Update "Project state" (code now exists, folder map), replace the test command with the TestRunnerBridge/MCP flow, and add the builder menus and the static-reset rule.

- [ ] **Step 1: Run every test (`""`).** Expected: `RESULT: PASS`, with a total count ≥ the sum of the earlier tasks.
- [ ] **Step 2: Scripted full run in `Game.unity`.** Use the Task 14 RunCommand flow, but pick a buff or weapon at every MathGate, including one unarmed run that chooses `KeepUnarmed` every time.
  - Expected:
    - Victory both times.
    - The bare-hand run shows the banner, and the other doesn't.
    - The HUD level counter goes 1→5.
    - The Console has no errors, and no warnings from `Razef.*`.
  - Capture one screenshot per level with debug on.
- [ ] **Step 3: Windows build.** Run `BuildPipeline.BuildPlayer(new[] { "Assets/_Game/Scenes/Game.unity" }, "Builds/Windows/RazefRevengeJourney.exe", BuildTarget.StandaloneWindows64, BuildOptions.None)` via RunCommand. Expected: `BuildResult.Succeeded`.
- [ ] **Step 4: WebGL build.** Run the same with `BuildTarget.WebGL` to `Builds/WebGL`. This can take more than 10 minutes. Expected: `Succeeded`. If it fails, report the errors instead of working around them.
- [ ] **Step 5: Ask the user to play-test.** Have them launch the Windows build or Play `Game.unity`, then gather their feedback.
- [ ] **Step 6: Update the docs** as listed under Files.
- [ ] **Step 7: Commit** (if approved): `docs: prototype complete, play/debug/build instructions`. **Don't push.**
