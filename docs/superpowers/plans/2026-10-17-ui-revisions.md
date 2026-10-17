# UI Revisions (ID/EN, copy, Victory "Fajar Emas") Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add an Indonesian/English language option covering every player-facing text, apply the copy revisions (version footer, no em-dash, "Pilih kartu", no font credit, S2/G1 narration), and replace the Victory screen with the "Fajar Emas" design.

**Architecture:**
- A pure `Loc` service holds the current language and two immutable string tables (`StringsId`, `StringsEn`).
- Static labels carry a key in a `LocalizedText` component that re-renders on `Loc.Changed`. Dynamic text (`RunText`, `StatPreview`, HUD, views) is formatted through `Loc` at draw time.
- Data assets keep their Indonesian `displayName` / `benefitText` / `tradeoffText` as a fallback; the shown text comes from keys built from each asset's `id`.
- Victory gets its own layout inside `EndScreenView`, sequenced by a new `VictoryReveal` component. Game Over is unchanged apart from translation.

**Tech Stack:**
- Unity 6000.6, uGUI + TextMeshPro, Input System
- Unity MCP for Editor operations
- Playwright MCP to rasterize the laurel SVG

**Spec:** [docs/superpowers/specs/2026-10-17-ui-revisions-design.md](../specs/2026-10-17-ui-revisions-design.md) (Indonesian). It builds on [2026-10-14-ui-overhaul-design.md](../specs/2026-10-14-ui-overhaul-design.md). Read `CLAUDE.md` for project gotchas.

## Global Constraints

- **Copy:** every ID and EN string is exactly as in spec §4. The tables in §4.3 and §4.4 are the source of truth for the string tables.
- **No em-dash:** no U+2014 in any string table value or any TMP text in a UI prefab or scene. Keep the en-dash in `1–4` and the arrow `→`.
- **Language:**
  - Default is Indonesian.
  - Saved in PlayerPrefs `razef.language` (0 = Id, 1 = En).
  - Applies immediately, with no restart.
  - A key missing in EN falls back to ID, then to the key itself.
- **Number format:** ID uses a decimal comma (`3,75`), EN a decimal point (`3.75`). The unit "poin" becomes "pts" in EN.
- **Not translated:**
  - the GDD log string `ThreatEstimate.Format` ("Threat Level: …"), which stays English and byte-identical;
  - Unity quality-level names.
- **Footer:** `"v" + Application.version` (currently `v0.1.0`).
- **Narration:**
  - Safe Room = S2;
  - MathGate = G1;
  - both exactly as in spec §4.1;
  - the subtitle box allows 2 lines with auto-size (min 18 px).
- **Victory colors:** `goldHi #FFF1C4`, `goldDeep #B8862E`, `victory #E8C46A`.
- **Victory timings:** the values in spec §5.2. All motion uses unscaled time.
- **Project rules (CLAUDE.md):**
  - Static mutable state is reset in `[RuntimeInitializeOnLoadMethod(SubsystemRegistration)]`.
  - Event subscriptions are removed in `OnDisable` / `OnDestroy`.
  - Views never write `Time.timeScale`.
  - Text is created through `UIKit.Text`.
  - Builders run in `BuilderUtil.InScratchScene`.
  - Never edit `.cs` files while the Editor is in Play.
- **Git:** don't run git. Hand the user the commands at the end.
- **Docs:** update `docs/razef-design.md` (Indonesian) in the last task.

### How to compile, test and check
Same as the previous plan:
- **Compile:** RunCommand `AssetDatabase.Refresh()`, then check `Unity_GetConsoleLogs`.
- **Test:** `Razef.Editor.TestRunnerBridge.RunEditMode("<filter>")`, then read `Temp/razef-test-results.txt`. Expected first line: `RESULT: PASS`.
- **Play:** enter Play paused, then drive frames with `DevTools.StepFrames(n)`.
- **Capture:** `DevTools.CaptureWithUI(name, 1920, 1080)`.

## Review Focus

1. **Switching language while Pengaturan is open** (in the main menu or the pause menu):
   - every label and stepper value on the page re-renders at once (Jendela → Windowed, Mati → Off);
   - every stepper keeps its index;
   - the home menu behind the page is already translated when the player goes back. (Task 4)
2. **A language picked in the main menu must hold in the game**, and playing `Game.unity` directly must also apply the saved language, since `GameManager.Awake` calls `SettingsApplier.Apply`. (Task 4)
3. **The longest EN strings must not overflow:**
   - `Hammer Move penalty removed (normal Move)` on a card;
   - `AI DEBUG (F1) ON START`;
   - the EN narration subtitles (2 lines);
   - the title `CHOOSE YOUR WEAPON`;
   - the pause status with a 4-buff build in EN.

   (Task 4)
4. **Victory skip input:**
   - Enter or a click during the reveal only finishes the reveal: it must not also trigger TRY AGAIN or MAIN MENU;
   - holding Enter from the killing blow must not skip the reveal and press a button in the same frame. (Task 6)
5. **EN number format leaks:**
   - no comma decimals anywhere in EN (cards, end-screen table, pause status, HUD);
   - percents and seconds format correctly (`0.3 s → 0.8 s`, `20% → 10%`). (Task 2)

---

### Task 1: Localization core and string tables

**Files:**
- Create: `Assets/_Game/Scripts/Localization/Language.cs`, `Loc.cs`, `StringsId.cs`, `StringsEn.cs`, `LocalizedText.cs` (namespace `Razef.Localization`)
- Modify: `Assets/_Game/Scripts/UI/Model/GameSettings.cs`, adding a `Language` property and the key `razef.language`
- Test: `Assets/_Game/Tests/EditMode/LocTests.cs`, plus an extension of `GameSettingsTests.cs`

**Interfaces:**
- Produces:
  - `enum Language { Id, En }`
  - `static class Loc`:
    - `Language Current`
    - `void Set(Language l)`, which raises `Changed` only when the language actually changes
    - `string T(string key)`, with fallback EN → ID → key
    - `string T(string key, params object[] args)` (uses `string.Format`)
    - `string Number(float v)`, formatting `0.##` with a comma for Id and a point for En
    - `event Action Changed`
    - `IReadOnlyDictionary<string,string> Table(Language l)`
    - `ResetStatics()`, reset at SubsystemRegistration to `Id`
  - Name helpers on `Loc`, falling back to the asset field when the key is missing:
    - `WeaponName(WeaponDefinition w)` → `weapon.<id>.name`
    - `BuffName(BuffDefinition b)` → `buff.<id>.name`
    - `BuffBenefit(BuffDefinition b)` → `buff.<id>.benefit`
    - `BuffTradeoff(BuffDefinition b)` → `buff.<id>.tradeoff`
    - `EnemyName(string enemyId, string fallback)` → `enemy.<id>.name`
  - `class LocalizedText : MonoBehaviour` (`[RequireComponent(typeof(TMP_Text))]`):
    - fields `string key`, `bool upperCase`
    - `void Refresh()`
    - subscribes to `Loc.Changed` in `OnEnable` and unsubscribes in `OnDisable`
  - `GameSettings.Language Language { get; set; }`, with `KeyLanguage = "razef.language"`, default `Language.Id`; an out-of-range stored value falls back to `Id`.
- **Key scheme.** Every key consumed by later tasks lives in both tables, using these names:
  - `menu.start|howto|settings|credits|quit`, `menu.subtitle` ("JOURNEY")
  - `pause.title|resume|restart|mainmenu|hint`
  - `settings.title|language|display|resolution|quality|master|music|sfx|debug|back|hint`, `settings.windowed|fullscreen|off|on`, `settings.lang.id` ("Indonesia"), `settings.lang.en` ("English")
  - `howto.title|controls|flow|legend`
  - `howto.key.move|aim|attack|dodge|altar|pick|pause|debug` (the action words), `howto.flow.0..3`, `howto.legend.0..4`
  - `credits.title|subtitle|name|nrp`
  - `choice.saferoom.title|saferoom.subtitle|mathgate.title|mathgate.subtitle|keep|hint`, `choice.threat` (format `{0}` melee, `{1}` ranged), `choice.threat.label`
  - `card.newweapon`, `card.buff` (`{0}` = weapon), `card.take`, `card.switch`, `card.oldbuffs`
  - `prompt.altar`
  - `hud.saferoom`, `hud.level` (`{0}` / `{1}`), `hud.enemies` (`{0}`)
  - `run.saferoom`, `run.level` (`{0}` / `{1}`)
  - `end.gameover|victory|level|time|kills|build|retry|mainmenu|barehand`, `epitaph.gameover.0..3`, `epitaph.victory.0..1`
  - `stat.max_hp|damage|attack_delay|range|move|defense|aoe|cast_delay|projectiles|lifesteal|knockback|homing`
  - `weapon.<id>.name` for `fists, sword, spear, hammer, bow, staff`
  - `buff.<id>.name|benefit|tradeoff` for the 15 buff ids
  - `enemy.<id>.name` for `vanguard, vanguard_elite, flanker, shooter`

  ID values reproduce the current in-game copy with spec §3/§4 changes applied. EN values come from spec §4.3/§4.4.

- [ ] **Step 1: Write the failing tests** in `LocTests`:
  ```csharp
  [Test] public void Tables_HaveSameKeys() { CollectionAssert.AreEquivalent(Loc.Table(Language.Id).Keys, Loc.Table(Language.En).Keys); }
  [Test] public void Tables_HaveNoEmDash() { /* every value of both tables: Assert.IsFalse(v.Contains('—'), key) */ }
  [Test] public void Missing_FallsBackToKey_AndNeverEmpty() { Loc.Set(Language.En); Assert.AreEqual("no.such.key", Loc.T("no.such.key")); foreach (var k in Loc.Table(Language.Id).Keys) Assert.IsNotEmpty(Loc.T(k), k); }
  [Test] public void Set_RaisesChangedOnlyOnChange() { int n = 0; Loc.Changed += () => n++; Loc.Set(Language.En); Loc.Set(Language.En); Assert.AreEqual(1, n); }
  [Test] public void Number_UsesLanguageDecimal() { Loc.Set(Language.Id); Assert.AreEqual("3,75", Loc.Number(3.75f)); Loc.Set(Language.En); Assert.AreEqual("3.75", Loc.Number(3.75f)); }
  [Test] public void DataAssets_AllHaveNameKeys() { /* every WeaponDefinition, BuffDefinition, EnemyDefinition under Assets/_Game/Data: weapon/buff/enemy name keys exist; every buff has benefit + tradeoff keys */ }
  [Test] public void Copy_MatchesSpec() { /* spot-check exact values: settings.lang.en == "English"; choice.saferoom.subtitle (Id/En) == spec S2; choice.mathgate.subtitle == spec G1; weapon.staff.name En == "Magic Staff"; buff.lightweight_alloy.benefit En == "Hammer Move penalty removed (normal Move)"; epitaph.victory.0 En == "Razef's revenge is complete." */ }
  ```
  - Add `[TearDown] Loc.Set(Language.Id)` so other tests always see the default.
  - In `GameSettingsTests`: `Language_DefaultsToId_RoundTrips_InvalidFallsBack` (stored 7 → `Id`).
- [ ] **Step 2: Run** `Razef.Tests.LocTests` and `GameSettingsTests`. Expected: FAIL (compile).
- [ ] **Step 3: Implement** the five files and `GameSettings.Language`. `LocalizedText.Refresh` sets `text = upperCase ? T(key).ToUpperInvariant() : T(key)`.
- [ ] **Step 4: Run** the tests, then the full suite. Expected: PASS, and the existing 243 stay green.

### Task 2: Game data and dynamic copy through `Loc`

**Files:**
- Modify:
  - `Scripts/Progression/StatPreview.cs`: labels become `stat.*` keys; `FormatNumber` uses `Loc.Number`; "pts" handled where buffs mention points, which is buff text only.
  - `Scripts/Progression/ChoiceOption.cs`: `DisplayName` → `Loc.WeaponName` / `Loc.BuffName` / `Loc.T("choice.keep")`.
  - `Scripts/Levels/ThreatEstimate.cs`: `ThreatSummary.Groups` element becomes `(int Count, string Id, string Name)`. `Format` keeps using `Name` (the English `displayName`); `RunText.ThreatRow` uses `Loc.EnemyName(Id, Name)`.
  - `Scripts/UI/Model/RunText.cs`: every literal comes from `Loc`.
  - `Scripts/UI/Model/EndScreenText.cs`: line lists become key lists (`epitaph.*`), and `Pick` returns `Loc.T` of the chosen key.
  - `Scripts/UI/Model/Credits.cs`: `FontCredit` is removed.
  - `Scripts/Core/GameManager.cs`: `BuildSummary` names come from `Loc`.
  - `Scripts/UI/HUDView.cs` and `Scripts/UI/GameUI.cs`: names and HUD strings come from `Loc`.
- Test: update `RunTextTests`, `StatPreviewTests`, `EndScreenTextTests`, `CreditsTests` and `ThreatEstimateTests` (Groups shape), and add EN cases.

**Interfaces:**
- Consumes: Task 1 `Loc`, `Language`, and the key scheme.
- Produces:
  - `RunText.Level(int)`, `PauseStatus(...)`, `CardKind/CardBenefit/CardTradeoff`, `Stats(...)`, `ThreatRow(...)`: same signatures, now localized.
  - `EndScreenText.GameOverKeys` and `VictoryKeys` (`IReadOnlyList<string>`).
  - `EndScreenText.Pick(bool victory, System.Random rng)` keeps its signature and returns translated text.
  - `ThreatSummary.Groups` is `IReadOnlyList<(int Count, string Id, string Name)>`.

- [ ] **Step 1: Write and update the failing tests.**
  - `RunTextTests`:
    - `PauseStatus_En`: `Loc.Set(En)`, then `PauseStatus(3, …)` with sword + heavy_blade names from `Loc` == `"Level 3 / 5 · Sword + Heavy Blade · 07:42"`.
    - `CardTexts_En`: `"NEW WEAPON"`, `"BUFF · SWORD"`, `"Switch weapon"`, `"Take this weapon"`, `"Old buffs are lost"`, and the En benefit of heavy_blade == `"Damage ×1.7"`.
    - `ThreatRow_En`: contains `"Next threat"` and `"4 Melee"`.
    - Existing ID expectations stay as they are, with ID values unchanged.
  - `StatPreviewTests`:
    - `Diff_En_UsesPointDecimalsAndEnLabels`: a spear-vs-fists preview contains a delta labelled `"Attack Delay"`, with `"0.4 s"`-style values and no `','` in `Before` or `After`.
    - ID cases keep `"Jeda Serang"` and `"3,75"`.
  - `EndScreenTextTests`: `Lines_ExactlyAsSpec` runs per language over `GameOverKeys` and `VictoryKeys` against the spec §4.3 strings.
  - `CreditsTests`: drop the `FontCredit` assertion.
  - `ThreatEstimateTests.Summarize_Level5`: groups == `[(2,"vanguard_elite","Vanguard Elite"), (1,"flanker","Flanker"), (2,"shooter","Shooter")]`. The three `Format` tests are unchanged.
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement** the modifications listed under Files.
- [ ] **Step 4: Run** the full suite. Expected: PASS.

### Task 3: Builders, keys, and copy revisions

**Files:**
- Modify:
  - `Editor/Builders/UIKit.cs`:
    - add `TextKey(t, parent, name, key, font, size, color, align, spacing = 0, upper = false)`, which creates the text via `Text`, attaches `LocalizedText`, and sets the initial text to the Id value;
    - `MenuButton`, `Stepper`, `SliderRow` and `ActionButton` take a **key** instead of a label.
  - `UIPagesBuilder.cs`, `MainMenuBuilder.cs` and `UIBuilder.cs`: every static label uses a key.
  - **Main menu:**
    - footer = `"v" + Application.version`, with no key;
    - subtitle `JOURNEY` flanked by two `theme.diamond` images tinted `potion` (12 px, gap 18 px).
  - **Cara Main:**
    - legend lines use `"Warna: arti"` keys;
    - the `1–4` row uses `howto.key.pick`.
  - **Kredit:** the font line is removed.
  - **Choice panel:** the subtitle box grows to 2 lines (height 64, auto-size min 18, wrap on).
  - **Settings:** a LANGUAGE row is first, `MenuStepperItem language`.
- Test: update `UIPagesTests`, `MainMenuTests`, `UIPrefabTests`, `PauseMenuViewTests`, and the menu-label tests, which compare against the **Id table values**. Add `LocalizedPrefabTests`.

**Interfaces:**
- Consumes: Task 1 keys and `LocalizedText`.
- Produces:
  - `SettingsView.language` (`MenuStepperItem`), first in `menu.items`.
  - The settings row order becomes `[BAHASA, LAYAR, RESOLUSI, KUALITAS GRAFIS, VOLUME UTAMA, MUSIK, EFEK, AI DEBUG (F1) SAAT MULAI, KEMBALI]`.
  - `MainMenuUI.footer` (`TMP_Text`).

- [ ] **Step 1: Write the failing tests.**
  - `LocalizedPrefabTests`:
    - `AllLocalizedText_KeysExist`: for every `LocalizedText` in GameUI, MainMenuUI and the three page prefabs, `Loc.Table(Id).ContainsKey(key)` holds.
    - `NoEmDash_InUiPrefabsOrMainMenuScene`: every `TMP_Text.text` in those prefabs and in `MainMenu.unity` (opened additively) has no `'—'`.
    - `MainMenu_FooterIsVersionOnly`: footer text == `"v" + Application.version`.
    - `Credits_HasNoFontLine`: no TMP text contains `"Font:"`.
    - `HowTo_PickRowHasNoMathGate`: the text next to the `1–4` key == `Loc.T("howto.key.pick")` and does not contain `"MathGate"`.
  - Update `UIPagesTests.SettingsPrefab_HasRowsInOrder` to the new 9-row order, with `language` first.
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement** the builder changes, then run `UIPagesBuilder.BuildAll()`, `UIBuilder.BuildGameUI(true)` and `SceneBuilder.BuildMainMenuScene()`, and reopen `Game.unity`.
- [ ] **Step 4: Run** the full suite. Expected: PASS. Capture the main menu, Cara Main and Kredit to check the visible copy.

### Task 4: Live language switching in views and settings

**Files:**
- Modify:
  - `Scripts/UI/Pages/SettingsView.cs`:
    - bind the language stepper (`settings.lang.id/en`);
    - on change, set `GameSettings.Language` → Save → Apply. `Apply` calls `Loc.Set`;
    - re-render its own option texts on `Loc.Changed`, keeping indices.
  - `Scripts/UI/Kit/SettingsApplier.cs`: `Apply` also calls `Loc.Set(s.Language)`.
  - `ChoicePanelView.cs`, `ChoiceCardView.cs`, `PauseMenuView.cs`, `EndScreenView.cs` and `HUDView.cs`:
    - re-render their dynamic texts on `Loc.Changed` while shown, by storing the last request, build and summary;
    - subscribe in `OnEnable` and unsubscribe in `OnDisable`.
  - `MainMenuUI.cs`: no change beyond Apply ordering (Apply before the first Refresh).
- Test: `LanguageSwitchTests` (EditMode, prefab contents, calls `LocalizedText.Refresh` and view relabel methods directly).

**Interfaces:**
- Consumes: Tasks 1–3.
- Produces:
  - `SettingsView.Relabel()`
  - `ChoicePanelView.Relabel()` (re-runs `Show` content with the stored request without reopening the modal)
  - `PauseMenuView.Relabel()` (status line)
  - `EndScreenView.Relabel()`

- [ ] **Step 1: Write the failing tests** (Review Focus 1, 2, 3):
  ```csharp
  [Test] public void Settings_LanguageRow_SwitchesAndKeepsIndices() { /* Bind(settings, noop); fullscreen at 1; language.Adjust(+1) → settings.Language == En; Loc.Current == En; fullscreen.valueText contains "Fullscreen"; debugOnStart shows "Off"; indices unchanged */ }
  [Test] public void Apply_SetsLoc() { /* GameSettings with Language En → SettingsApplier.Apply → Loc.Current == En (resolution/quality untouched in Editor) */ }
  [Test] public void ChoicePanel_RelabelsOnSwitch() { /* Show MathGate (Id) → Loc.Set(En) → titleText == "MATHGATE", subtitle == spec G1 EN, a buff card kind starts "BUFF · ", stats contain no ',' decimal */ }
  [Test] public void LongEnStrings_DoNotOverflow() { /* En: card with lightweight_alloy benefit, settings row "AI DEBUG (F1) ON START", Safe Room subtitle (2 lines max), title "CHOOSE YOUR WEAPON", pause status 4-buff build: each ForceMeshUpdate → isTextOverflowing false (activate objects first) */ }
  ```
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement.**
- [ ] **Step 4: Run** the full suite. Expected: PASS.
- [ ] **Step 5: Play check.**
  1. In the MainMenu, open Pengaturan, switch to English, then go Back. The home menu reads Start…Quit.
  2. Press Start. The HUD reads `ENEMIES · n` in combat, and the MathGate reads EN with point decimals.
  3. Pause, then go to Main Menu. The menu is still EN.
  4. Capture each step.
  5. Delete the `razef.*` PlayerPrefs afterwards (none existed before the test).

### Task 5: Victory art and theme

**Files:**
- Create: `Assets/_Game/Art/Source/laurel.svg` and `laurel-render.html` (the crest from the mockup: laurel branches + diamond gem, viewBox 330×70), and `Assets/_Game/Art/UI/laurel.png`, rendered at 4× (1320×280) via Playwright with `omitBackground`.
- Modify:
  - `Scripts/UI/UiTheme.cs`: `goldHi #FFF1C4`, `goldDeep #B8862E`; sprites `rays`, `vignetteGold`, `laurel`, `ribbon`.
  - `Editor/Builders/UIArtBuilder.cs`:
    - `rays.png` 512×512: 24 beams with a 15° period and 6° beam width, alpha 0.16, radial mask (1 inside 8% of the radius, 0.7 at 22%, 0 at 52%);
    - `vignette_gold.png` 256×256: transparent until 45%, then `rgba(90,60,10,.45)` at the corner;
    - `ribbon.png` 512×32: transparent → `potion` at 18% → `#B9FFE0` at 50% → `potion` at 82% → transparent, full alpha along the centre rows;
    - import `laurel.png` as a sprite.
- Test: extend `UiThemeTests`: `Theme_GoldColorsMatchSpec` and `Theme_VictorySpritesAssigned`.

**Interfaces:**
- Produces: `UiTheme.goldHi`, `goldDeep`, `rays`, `vignetteGold`, `laurel`, `ribbon`.

- [ ] **Step 1: Write the failing tests.** Hex checks for the two new colors; non-null checks for the four sprites.
- [ ] **Step 2: Run.** Expected: FAIL.
- [ ] **Step 3: Implement.** Write and render the SVG (Read the PNG to check it), then run `UIArtBuilder.BuildAll()`.
- [ ] **Step 4: Run** the tests. Expected: PASS. Capture a contact sheet of the four sprites over a dark background and Read it.

### Task 6: Victory layout and `VictoryReveal`

**Files:**
- Create: `Assets/_Game/Scripts/UI/VictoryReveal.cs`
- Modify: `Scripts/UI/EndScreenView.cs`, `Editor/Builders/UIBuilder.cs` (`BuildEndScreen`), and `Scripts/UI/Kit/UiInput.cs` (add `bool ClickPressed` from `UI/Click`, latched like the others)
- Test: `Assets/_Game/Tests/EditMode/VictoryTests.cs`, and update `UIPrefabTests.EndScreen_*`

**Interfaces:**
- Consumes: Task 5 sprites and colors; `MoteField` gains public `Vector2 xRange` (default `(0.45, 0.95)`; Victory uses `(0.05, 0.95)`).
- Produces:
  - `class VictoryReveal : MonoBehaviour`:
    - fields: `RectTransform rays`, `CanvasGroup crest, banner, epitaph, plaque, build, buttons`, `RectTransform titleRoot`, `TMP_Text title, timeValue, killValue`, `MenuButtonItem retryItem, mainMenuItem`, `MenuList menu`
    - `void Play(float seconds, int kills)`: resets everything and starts the §5.2 timeline
    - `void Skip()`: jumps to the end state, with final numbers
    - `bool Done`
    - the buttons have `interactable = false` until `Done`
    - rays rotate at 360°/40 s
    - the title shine sweeps every 3.2 s (per-character vertex colors)
    - all timing uses `Time.unscaledDeltaTime`
  - `EndScreenView`:
    - new fields `GameObject gameOverLayout`, `VictoryReveal victory`, `TMP_Text victoryEpitaph, victoryLevel, victoryBuild`, `GameObject victoryBanner`, `Image vignetteGold`
    - `MenuList ActiveMenu` (`victory.menu` when won, else `menu`)
    - `Show` keeps its signature
    - while won and `!victory.Done`, `Update` calls `victory.Skip()` on Submit or Click and does **not** tick the menu that frame
    - the input latch on Show also covers Submit (a held Enter must be released before it can skip)
  - Builder: the Victory layout per spec §5.1 (layers 1–5; title Cinzel 900, 84 px, spacing 14, TMP vertex gradient `goldHi` → `goldDeep`; plaque 3 columns; buttons ActionButton with a gold border for the primary).

- [ ] **Step 1: Write the failing tests** (Review Focus 4):
  ```csharp
  [Test] public void Victory_ShowsGoldLayout_GameOverDoesNot() { /* Show(victory summary) → victory layout active, gameOverLayout inactive, vignetteGold active, red vignette inactive; Show(game over) → the reverse */ }
  [Test] public void Skip_FinishesReveal_WithFinalNumbers() { /* Show(victory, PlayTime 754, Kills 21) → !Done; Skip() → Done; every CanvasGroup alpha == 1; timeValue == RunText.Clock(754); killValue == "21" */ }
  [Test] public void Buttons_InactiveUntilDone() { /* retry counter; before Skip: ActiveMenu.Submit() → 0 calls; after Skip: Submit → 1 call */ }
  [Test] public void BareHandBanner_OnlyWhenEarned() { /* BareHandRun true → victoryBanner active; false → inactive */ }
  ```
  Update `UIPrefabTests.EndScreen_HasRetryAndMainMenu` to check both menus' labels against the Id table (`end.retry`, `end.mainmenu`).
- [ ] **Step 2: Run** them. Expected: FAIL.
- [ ] **Step 3: Implement,** then run `UIBuilder.BuildGameUI(true)`.
- [ ] **Step 4: Run** the full suite. Expected: PASS.
- [ ] **Step 5: Play check.**
  1. Trigger Victory with the bare-hand banner (`endScreen.Show` with a victory summary).
  2. Capture at 0.4 s (stamp), 1.2 s and 2.5 s (end), and compare with mockup A (`.superpowers/brainstorm/881-1792239972/content/victory-options.html`; render it at the 912 px preview width as before).
  3. Press Enter during the reveal: it only skips, and TRY AGAIN fires on the next press.
  4. Repeat the check in EN.

### Task 7: Docs, end-to-end check, builds

**Files:**
- Modify:
  - `docs/razef-design.md`: §1 controls (language), §8 UI (bilingual, Victory "Fajar Emas", copy rules), §12 test count, changelog entry.
  - `CLAUDE.md`: `Razef.Localization` in the code layout; the rule "player-facing text goes through `Loc` and both string tables; no em-dash".

- [ ] **Step 1: Run the full suite.** Expected: `RESULT: PASS`, with the count above 243.
- [ ] **Step 2: End-to-end check in EN.**
  1. Main menu → Start → Safe Room pick → L1 clear → MathGate → pause → Main Menu → switch back to ID.
  2. Expect every screen in the chosen language and no em-dash in the captures.
- [ ] **Step 3: Build** Windows and WebGL (scenes `[MainMenu, Game]`). Expected: both Succeeded. Run the `.exe` for a 15 s smoke test and check the log has no exceptions.
- [ ] **Step 4: Update the docs.**
- [ ] **Step 5: Hand the user the git commands,** listing explicit paths.
