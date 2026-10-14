# UI Overhaul ("Lab Alkemis Malam") Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Add a main menu scene and replace every in-game UI screen (HUD, MathGate/Safe Room choice, pause, Game Over/Victory, plus shared How-to-play / Settings / Credits pages) with the approved "Lab Alkemis Malam" design.

**Architecture:**
- Pure C# models carry the testable logic: menu cursor, page stack, settings + store, credits/epitaph data.
- Small MonoBehaviours turn those models into widgets: menu list rows, steppers, sliders, page host, mote field.
- All art is generated or imported by editor builders: `UIArtBuilder` makes the PNGs and the `UiTheme` asset; `UIBuilder` and `SceneBuilder` build the prefabs and the `MainMenu` scene.
- Scene flow: `MainMenu` (build index 0) → `Game` (index 1).

**Tech Stack:**
- Unity 6000.6 with uGUI and TextMeshPro
- Input System project-wide actions (`UI/Navigate`, `UI/Submit`, `UI/Cancel`, `Player/Pause`)
- Fonts: Fontsource static TTFs
- Headless Chromium via the Playwright MCP to rasterize the SVG silhouette
- Unity MCP for Editor operations

**Spec:** [docs/superpowers/specs/2026-10-14-ui-overhaul-design.md](../specs/2026-10-14-ui-overhaul-design.md) (written in Indonesian). The project-level context is in `CLAUDE.md` and [docs/razef-design.md](../../razef-design.md).

## Global Constraints

- Colors come from spec §2.1 verbatim:
  - `ink #060C0E`, `glass #0C181B @0.94`, `brass #A88A4B`, `brassHi #E8D39A`
  - `potion #7FD6AD`, `rust #E07A6A`, `text #D6CCB3`, `muted #8A8170`
  - `menuIdle #B7AB92`, `menuOn #F5E3AD`, `danger #D7695A`, `victory #E8C46A`
  - HP fill `#B8483A`; background radial `#17383D → #0B1A1D → #050A0B`
- Fonts: **Cinzel 700/900** for titles, names, numerals and HUD labels. **Cormorant Garamond 600 + 600 italic** for menu items, body text and epitaphs. The fallback for missing glyphs (→, −, ◆) is TMP's LiberationSans SDF. Ornaments (◆) are sprites, not glyphs.
- UI copy is Indonesian, exactly as in spec §5 (menu labels, titles, epitaphs, credits).
- Credits are exact:
  - Sultan Hamdi Jailani Daulay — 5054241013
  - Ferri Adi Prasetya — 5054241019
  - Wijdan Razefi Al Hawwari — 5054241044
- All UI motion and fades use **unscaled** time. Views never write `Time.timeScale` directly; they go through `ModalStack` in game and through `SceneFlow` when changing scenes.
- Input:
  - Menus read `InputSystem.actions` `UI/Navigate`, `UI/Submit` and `UI/Cancel`.
  - In game, Esc arrives as `Player/Pause` through `GameUI`.
  - `Keyboard.current` is allowed only for the MathGate 1–4 keys.
  - Menu rows use `Navigation.None`, so uGUI never double-handles the keyboard.
- No statics with mutable state, because domain reload is off. Immutable `static readonly` data is fine.
- WebGL: hide **Keluar**, **Layar penuh** and **Resolusi** (`#if UNITY_WEBGL && !UNITY_EDITOR`).
- Builders stay idempotent and overwrite their outputs. Generated PNG and asset paths live under `Assets/_Game/Art/` and `Assets/_Game/Prefabs/UI/`.
- Don't run git. At the end, hand the user the git commands.
- Update `docs/razef-design.md` §8 (Indonesian) in the final task.

### How to compile, test and check (same as the previous plan)
- Compile with a RunCommand `AssetDatabase.Refresh()`, then check `Unity_GetConsoleLogs` for errors.
- Run tests with a RunCommand `Razef.Editor.TestRunnerBridge.RunEditMode("<filter or empty>")`, then `cat Temp/razef-test-results.txt`. Expected first line: `RESULT: PASS`. No scene may be dirty.
- Play checks:
  1. Enter Play paused.
  2. Make 1–2 no-op calls until `isPlaying` is true.
  3. Drive frames with `Razef.Editor.DevTools.StepFrames(n)`.
  4. Take screenshots with `DevTools.CaptureWithUI("x.png")`, then Read the PNG and compare it with the mockup `.superpowers/brainstorm/263-1791942506/content/screens-b-v2.html`.

## Review Focus

1. **Esc layering:**
   - main menu sub-page → Esc → main menu home;
   - pause sub-page (Cara Main or Pengaturan) → Esc → pause home;
   - pause home → Esc → resume;
   - Esc does nothing while the choice panel or end screen is open. (Task 6)
2. **Going to the main menu from a paused game** (timeScale 0) must leave the menu animating and the next "Mulai" unpaused. `SceneFlow` always restores timeScale 1. (Task 5)
3. **A saved resolution that's no longer available** (different monitor) falls back to the current resolution instead of applying a bogus size. (Task 2)
4. **Mouse and keyboard mixed:** hovering moves the keyboard cursor. Hidden or disabled rows are skipped (Keluar on WebGL, Keep-unarmed when absent, cards 4 in the Safe Room). (Task 2)
5. **Long strings don't overflow:**
   - the longest build line (e.g. "Panah + Spread Shot, Sniper String, Agility Draw, Agility Draw") in the pause status and the end table;
   - the longest card texts ("Penalti Move Palu dihapus (Move normal)").

   Text auto-sizes or wraps inside its box. (Task 6)

---

### Task 1: Fonts, art generation, `UiTheme`, silhouette

**Files:**
- Create: `Assets/_Game/Art/Fonts/` with `Cinzel-700.ttf`, `Cinzel-900.ttf`, `CormorantGaramond-600.ttf`, `CormorantGaramond-600-italic.ttf`, `OFL-Cinzel.txt`, `OFL-CormorantGaramond.txt`
- Create: `Assets/_Game/Art/Source/alchemist.svg` (the source art, refined from the mockup's `#alchemist` symbol) and `Assets/_Game/Art/Source/alchemist-render.html` (a transparent page that renders the SVG at 1100×2048 with the glow filter)
- Create: `Assets/_Game/Art/UI/alchemist.png` (rasterized)
- Create: `Assets/_Game/Scripts/UI/UiTheme.cs`
- Create: `Assets/_Game/Editor/Builders/UIArtBuilder.cs` (menu `Razef/Build/UI Art`)
- Test: `Assets/_Game/Tests/EditMode/UiThemeTests.cs`

**Interfaces:**
- Produces (namespace `Razef.UI`):
  - `class UiTheme : ScriptableObject`
  - Colors (public `Color` fields, named after spec tokens): `ink, glass, brass, brassHi, potion, rust, text, muted, menuIdle, menuOn, danger, victory, hpFill`
  - Fonts (`TMP_FontAsset`): `titleFont` (Cinzel 700), `titleHeavyFont` (Cinzel 900), `bodyFont` (Cormorant 600), `italicFont` (Cormorant 600 italic)
  - Sprites: `panel`, `panelHighlight`, `diamond`, `divider`, `highlightLeft`, `highlightCenter`, `background`, `fog`, `vignetteRed`, `mote`, `white`, `alchemist`
  - `static UiTheme Load()` is Editor-only (`#if UNITY_EDITOR`) and loads `Assets/_Game/Data/UiTheme.asset`. At runtime, views get the theme through a serialized reference.
  - `Razef.Editor.UIArtBuilder.BuildAll()` writes the PNGs, sets importer settings (Sprite, no mipmaps, bilinear, alphaIsTransparency, 9-slice borders where noted), creates the TMP font assets (dynamic, fallback LiberationSans SDF) and creates or updates `UiTheme.asset`.
- Generated PNG specs (`Assets/_Game/Art/UI/`):
  - `panel.png` 64×64: fill `glass`, 1 px `brass` edge, 1 px `brass@0.4` inner line inset 4 px, `ink` between. 9-slice border 6.
  - `panel_highlight.png`: same, but the inner line is `potion@0.6`.
  - `diamond.png` 16×16: anti-aliased rhombus in white, tinted at use.
  - `divider.png` 256×4: white line with alpha fading to 0 over the outer 20% at each end.
  - `highlight_left.png` 256×8: alpha 0.16 → 0 left to right. `highlight_center.png`: 0 → 0.16 → 0.
  - `background.png` 512×288: radial gradient centered at (72%, 45%) with the spec stops (0, 0.38, 0.75).
  - `fog.png` 4×128: vertical transparent → `#1E4646@0.35` (60%) → `#050A0B@0.95`.
  - `vignette_red.png` 256×256: transparent center (30%) → `#500A06@0.35` at the edges.
  - `mote.png` 16×16: soft white dot.
  - `white.png` 4×4.

- [ ] **Step 1: Download the fonts.** Put them in a fresh folder, then copy them into `Assets/_Game/Art/Fonts/`.
  - `https://cdn.jsdelivr.net/fontsource/fonts/cinzel@latest/latin-700-normal.ttf` → `Cinzel-700.ttf`
  - `…/cinzel@latest/latin-900-normal.ttf` → `Cinzel-900.ttf`
  - `…/cormorant-garamond@latest/latin-600-normal.ttf` → `CormorantGaramond-600.ttf`
  - `…/cormorant-garamond@latest/latin-600-italic.ttf` → `CormorantGaramond-600-italic.ttf`
  - `https://raw.githubusercontent.com/google/fonts/main/ofl/cinzel/OFL.txt` and `…/ofl/cormorantgaramond/OFL.txt` → the OFL files

  Verify with `file` that each `.ttf` is "TrueType Font data".
- [ ] **Step 2: Write the silhouette.**
  - Write `alchemist.svg` (viewBox `0 0 420 720`, black fill `#04090A`): a hooded cloak with a shoulder mantle, a sleeve reaching the staff, a staff with a crook, a flask on a chain glowing `potion`, three belt vials, and two `potion` eye glints. The hem should be more ragged than in the mockup.
  - Write `alchemist-render.html`, which shows the SVG at 1100×2048 on a transparent background with the rim light `drop-shadow(0 0 2px #7FD6AD) drop-shadow(0 0 24px rgba(127,214,173,.25))`.
  - Rasterize it with the Playwright MCP: run `browser_run_code_unsafe` with `page.setViewportSize({width:1100,height:2048})`, `page.goto('file:///…/alchemist-render.html')`, and `page.screenshot({ path: '…/Assets/_Game/Art/UI/alchemist.png', omitBackground: true })`.
  - Read the PNG to eyeball it: there should be a transparent background, the silhouette fills ~95% of the height, and the glow is visible.
- [ ] **Step 3: Write the failing test.**
  ```csharp
  [Test] public void Theme_ColorsMatchSpec() {
      var t = UiThemeLoad(); // AssetDatabase.LoadAssetAtPath<UiTheme>("Assets/_Game/Data/UiTheme.asset")
      AssertHex("#060C0E", t.ink); AssertHex("#A88A4B", t.brass); AssertHex("#E8D39A", t.brassHi);
      AssertHex("#7FD6AD", t.potion); AssertHex("#E07A6A", t.rust); AssertHex("#D6CCB3", t.text);
      AssertHex("#8A8170", t.muted); AssertHex("#B7AB92", t.menuIdle); AssertHex("#F5E3AD", t.menuOn);
      AssertHex("#D7695A", t.danger); AssertHex("#E8C46A", t.victory); AssertHex("#B8483A", t.hpFill);
      AssertHex("#0C181B", t.glass); Assert.AreEqual(0.94f, t.glass.a, 0.01f);
  }
  [Test] public void Theme_FontsAndSpritesAssigned() { /* all 4 fonts and 12 sprites non-null; titleFont.fallbackFontAssetTable contains LiberationSans SDF */ }
  [Test] public void Panel_IsNineSliced() { /* theme.panel.border == new Vector4(6,6,6,6) */ }
  ```
  `AssertHex` compares RGB within 1/255.
- [ ] **Step 4: Compile and run `Razef.Tests.UiThemeTests`.** Expected: FAIL (`UiTheme` is missing, or the asset is null).
- [ ] **Step 5: Implement `UiTheme` and `UIArtBuilder.BuildAll()`,** then run the builder through MCP.
- [ ] **Step 6: Run the tests.** Expected: PASS. Capture a contact sheet: a temporary Canvas showing every sprite tinted, plus each font's sample "RAZEF'S REVENGE · Mulai → 25,5". Read it.

### Task 2: Pure models (cursor, page stack, settings, credits, epitaphs)

**Files:**
- Create in `Assets/_Game/Scripts/UI/Model/`: `MenuCursor.cs`, `PageStack.cs`, `GameSettings.cs` (+ `ISettingsStore`, `MemorySettingsStore`, `PlayerPrefsSettingsStore`), `Credits.cs`, `EndScreenText.cs`
- Test: `MenuCursorTests.cs`, `PageStackTests.cs`, `GameSettingsTests.cs`, `CreditsTests.cs`, `EndScreenTextTests.cs`

**Interfaces:**
- Produces (namespace `Razef.UI`):
  - `class MenuCursor`
    - `MenuCursor(int count, Func<int,bool> isAvailable)`, `int Index`
    - `int First()` (first available index, or −1)
    - `int Move(int delta)` wraps around and skips unavailable rows. When nothing is available, Index stays −1.
    - `void Set(int i)` is ignored if `i` is unavailable.
  - `class PageStack<T>`
    - `PageStack(T root)`, `T Top`, `int Depth`
    - `void Push(T)`
    - `bool Pop()` returns false and does nothing at the root.
    - `void Reset()` returns to the root.
    - `event Action<T,T> Changed` (from, to)
  - `interface ISettingsStore`
    - `bool Has(string)`
    - `float GetFloat(string,float)`, `int GetInt(string,int)`
    - `void SetFloat(string,float)`, `void SetInt(string,int)`
    - `void Save()`

    `MemorySettingsStore` (dictionary) and `PlayerPrefsSettingsStore` implement it.
  - `class GameSettings`
    - Constructor: `GameSettings(ISettingsStore store, bool defaultFullscreen, int defaultWidth, int defaultHeight, int defaultQuality)`
    - Properties: `bool Fullscreen`, `int Width`, `int Height`, `int Quality`, `float MasterVolume`, `float MusicVolume`, `float SfxVolume`, `bool DebugOnStart`
    - `void Load()`, `void Save()`
    - `static (int w, int h) ResolveResolution(int w, int h, IReadOnlyList<(int w,int h)> available, (int w,int h) current)`
    - Keys: `razef.fullscreen`, `razef.width`, `razef.height`, `razef.quality`, `razef.vol.master`, `razef.vol.music`, `razef.vol.sfx`, `razef.debugOnStart`
    - Defaults: master 0.8, music 0.7, sfx 0.8, debugOnStart false.
    - Setters clamp volume to [0,1]. Load falls back to the default for negative quality or a non-positive size.
  - `static class Credits`
    - `string Course = "ETS Gim Cerdas"`
    - `IReadOnlyList<(string Name, string Nrp)> Members` (spec order)
    - `string FontCredit = "Font: Cinzel & Cormorant Garamond (SIL OFL)"`
  - `static class EndScreenText`
    - `IReadOnlyList<string> GameOverLines`, `VictoryLines` (exact spec §5.4 strings, including the closing period)
    - `string Pick(bool victory, System.Random rng)`
  - `static class OptionCycle`: `int Step(int index, int count, int delta)` wraps around.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  // MenuCursorTests
  [Test] public void Move_WrapsBothWays() { var c = new MenuCursor(3, _ => true); c.Set(0); Assert.AreEqual(2, c.Move(-1)); Assert.AreEqual(0, c.Move(+1)); }
  [Test] public void Move_SkipsUnavailable() { var c = new MenuCursor(4, i => i != 1 && i != 2); c.Set(0); Assert.AreEqual(3, c.Move(+1)); Assert.AreEqual(0, c.Move(+1)); }
  [Test] public void First_SkipsLeadingUnavailable() => Assert.AreEqual(2, new MenuCursor(3, i => i == 2).First());
  [Test] public void NothingAvailable_IndexMinusOne() { var c = new MenuCursor(2, _ => false); Assert.AreEqual(-1, c.First()); Assert.AreEqual(-1, c.Move(1)); }
  [Test] public void Set_Unavailable_Ignored() { var c = new MenuCursor(3, i => i != 1); c.Set(0); c.Set(1); Assert.AreEqual(0, c.Index); }
  // PageStackTests
  [Test] public void PushPop_ReturnsToRoot_AndRootCannotPop() { /* root "home"; Push "settings" → Top settings, Depth 2; Pop true → home; Pop false; Changed fired twice */ }
  // GameSettingsTests (MemorySettingsStore)
  [Test] public void Defaults() { /* fresh store: Fullscreen == ctor default, 1920x1080, Quality 2, Master .8 Music .7 Sfx .8, DebugOnStart false */ }
  [Test] public void Volume_Clamped() { /* MasterVolume = 1.7 → 1; SfxVolume = -0.2 → 0 */ }
  [Test] public void SaveLoad_RoundTrips() { /* set all fields, Save, new GameSettings(sameStore).Load → equal */ }
  [Test] public void Load_InvalidValues_FallBackToDefaults() { /* store quality -3, width 0 → Quality default, Width/Height default */ }
  [Test] public void ResolveResolution_UnavailableFallsBackToCurrent() { /* (2560,1440) not in [(1920,1080),(1280,720)] → current (1920,1080); available one → itself */ }
  // CreditsTests
  [Test] public void Members_ExactlyAsSpec() { /* 3 entries, exact names and NRPs in order */ }
  // EndScreenTextTests
  [Test] public void Lines_ExactlyAsSpec() { /* GameOver 4 lines, Victory 2 lines, exact strings */ }
  [Test] public void Pick_FromMatchingList() { /* 50 seeds: Pick(false) ∈ GameOverLines, Pick(true) ∈ VictoryLines */ }
  [TestCase(0, 3, -1, 2)] [TestCase(2, 3, 1, 0)] [TestCase(1, 3, 1, 2)]
  public void OptionCycle_Wraps(int i, int n, int d, int expected) => Assert.AreEqual(expected, OptionCycle.Step(i, n, d));
  ```
- [ ] **Step 2: Run them.** Expected: FAIL (compile).
- [ ] **Step 3: Implement** the five files.
- [ ] **Step 4: Run the tests.** Expected: PASS, and the full suite stays green.

### Task 3: UI kit components

**Files:**
- Create in `Assets/_Game/Scripts/UI/Kit/`:
  - `UiInput.cs`
  - `MenuItemView.cs` (base) + `MenuButtonItem.cs`, `MenuStepperItem.cs`, `MenuSliderItem.cs`
  - `MenuList.cs`, `PageHost.cs`, `MoteField.cs`, `SettingsApplier.cs`, `SceneFlow.cs`
- Create: `Assets/_Game/Editor/Builders/UIKit.cs` (editor helpers shared by all UI builders)
- Test: `Assets/_Game/Tests/EditMode/MenuListTests.cs`

**Interfaces:**
- Consumes: Task 1 `UiTheme`; Task 2 `MenuCursor`, `PageStack<T>`, `GameSettings`, `OptionCycle`.
- Produces (namespace `Razef.UI`):
  - `class UiInput`, a plain class built per widget owner:
    - `UiInput()` enables the `UI` action map.
    - `int NavigateY()` and `int NavigateX()` return −1, 0 or +1 on press, with repeat after 0.35 s and then every 0.12 s (unscaled).
    - `bool SubmitPressed`, `bool CancelPressed`
    - `void Tick()` is called once per Update.
  - `abstract class MenuItemView : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler`
    - Fields: `TMP_Text label`, `Image highlight` (enabled only while selected)
    - `bool Available` = `isActiveAndEnabled && interactable`
    - `virtual void SetSelected(bool)` sets label color `menuOn` or `menuIdle` and shows or hides the highlight.
    - `virtual void Activate()`, `virtual void Adjust(int dir)`
    - `event Action<MenuItemView> Hovered`
  - `MenuButtonItem : MenuItemView` has `UnityEvent onActivate` (or `Action Activated`). `Adjust` does nothing.
  - `MenuStepperItem : MenuItemView`
    - Fields: `TMP_Text valueText`, `Button prev`, `Button next`
    - `void SetOptions(IReadOnlyList<string>, int index)`, `int Index`, `event Action<int> Changed`
    - `Adjust(dir)` and `Activate()` (+1) both call `OptionCycle.Step`. The value is shown as `‹  value  ›`.
  - `MenuSliderItem : MenuItemView`
    - Fields: `Slider slider`, `TMP_Text valueText` (shows a percent)
    - `float Value`, `event Action<float> Changed`
    - `Adjust(dir)` moves it by ±0.1.
  - `class MenuList : MonoBehaviour`
    - Fields: `List<MenuItemView> items`, `bool horizontal`, `bool selectFirstOnEnable = true`
    - `MenuItemView Selected`
    - `void Select(MenuItemView)`, `void Tick(UiInput)`
    - The vertical list moves with NavigateY, the horizontal list with NavigateX. The orthogonal axis calls `Adjust` on the selected item. Submit calls `Activate`.
    - Hover selects the hovered item.
    - Uses `MenuCursor` with `Available`.
  - `class PageHost : MonoBehaviour`
    - Fields: `CanvasGroup[] pages` (index 0 = home)
    - `PageStack<int> Stack`
    - `void Open(int page)`, `bool Back()`, `void ResetToHome()`
    - Fades 0.15 s unscaled. Only the top page is interactable and has `blocksRaycasts`.
    - `event Action<int> PageShown`
  - `class MoteField : MonoBehaviour`
    - Fields: `RectTransform area`, `Sprite mote`, `Color color`, `int count = 8`
    - Each mote rises 120–200 px over 6–9 s (unscaled), fading in over the first 15% and out over the last 30%, then respawns at a random x in 45–95% of the area width.
  - `static class SettingsApplier`
    - `void Apply(GameSettings s)` sets `Screen.SetResolution(w,h,fullscreen)` (skipped on WebGL), `QualitySettings.SetQualityLevel`, and `AudioListener.volume = master`.
    - `void ApplyDebugOnStart(GameSettings s)` calls `AIDebugMode.Set(true)` only when `DebugOnStart` is true; it never turns debug off.
  - `static class SceneFlow`
    - `const string MainMenu = "MainMenu", Game = "Game"`
    - `void LoadMainMenu()` and `void LoadGame()` set `Time.timeScale = 1` and then call `SceneManager.LoadScene`.
  - Editor `static class UIKit`. Every helper takes a `UiTheme`:
    - `Panel(parent, name, highlight=false)`
    - `Text(parent, name, string, TMP_FontAsset, float size, Color, TextAlignmentOptions, float spacing=0)`
    - `Divider(parent, width)` (line + center diamond)
    - `Diamond(parent, size, Color)`
    - `MenuButton(parent, label, style: Left|Center) → MenuButtonItem`
    - `Stepper(parent, label) → MenuStepperItem`
    - `SliderRow(parent, label) → MenuSliderItem`
    - `ActionButton(parent, label, primary) → MenuButtonItem` (bordered button for the end screen)
    - `Rect`, `Stretch`, `Place` (moved from UIBuilder)

- [ ] **Step 1: Write the failing test.** `MenuListTests`, EditMode, builds GameObjects in code:
  ```csharp
  [Test] public void Select_FirstAvailableOnEnable_SkipsHidden() { /* 3 MenuButtonItems, item0 gameObject inactive → after OnEnable Selected == item1 */ }
  [Test] public void Hover_MovesSelection() { /* invoke item2.OnPointerEnter(null) → Selected == item2, item2.highlight.enabled, item1 label color == theme.menuIdle */ }
  [Test] public void Stepper_AdjustWrapsAndRaisesChanged() { /* options [Mati, Aktif], index 1, Adjust(+1) → index 0, Changed(0) once, valueText contains "Mati" */ }
  [Test] public void Slider_AdjustClampsAndSteps() { /* Value .95, Adjust(+1) → 1.0; Value .05 Adjust(-1) → 0 */ }
  ```
- [ ] **Step 2: Run it.** Expected: FAIL (compile).
- [ ] **Step 3: Implement** the kit. Move `Rect`, `Stretch` and `Place` out of `UIBuilder` into `UIKit`, and keep `UIBuilder` compiling.
- [ ] **Step 4: Run the tests.** Expected: PASS, and the full suite stays green.

### Task 4: Shared pages (Cara Main, Pengaturan, Kredit)

**Files:**
- Create: `Assets/_Game/Scripts/UI/Pages/HowToPlayView.cs`, `SettingsView.cs`, `CreditsView.cs`
- Create: `Assets/_Game/Editor/Builders/UIPagesBuilder.cs`. It writes `Assets/_Game/Prefabs/UI/Pages/HowToPlay.prefab`, `Settings.prefab` and `Credits.prefab`.
- Test: `Assets/_Game/Tests/EditMode/UIPagesTests.cs`

**Interfaces:**
- Consumes: Tasks 1–3.
- Produces:
  - `HowToPlayView` has a `MenuList menu` holding a single `MenuButtonItem back` and `event Action Back`. Layout follows spec §5.5:
    - Panel with title "CARA MAIN" (Cinzel, `brassHi`, spacing 6) and a divider.
    - Left column: controls table, keys in Cinzel `potion`, descriptions in Cormorant `text`:
      - WASD Bergerak; Mouse Membidik; Klik kiri Menyerang; Space Dodge; E Altar Grimoire; 1–4 Pilih kartu MathGate; Esc Jeda; F1 AI Debug
    - Right column:
      - "ALUR" with 4 numbered lines (Safe Room → Kalahkan semua musuh → Altar Grimoire / MathGate → Pintu ke level berikutnya)
      - "LEGENDA F1" with 5 lines and colored swatches (kuning FOV, merah Line of Sight, cyan jalur NavMesh, teks State/Target/skor, bola hijau/merah cover)
    - "KEMBALI" button.
  - `SettingsView` has `MenuList menu` and the rows below, plus `void Bind(GameSettings s)` and `event Action Back`:
    - `MenuStepperItem fullscreen` (Jendela / Layar Penuh)
    - `MenuStepperItem resolution` (`"{w} × {h}"`, distinct from `Screen.resolutions`)
    - `MenuStepperItem quality` (`QualitySettings.names`)
    - `MenuSliderItem master, music, sfx`
    - `MenuStepperItem debugOnStart` (Mati / Aktif)
    - `MenuButtonItem back`

    Every change writes to the `GameSettings`, then calls `Save()` and `SettingsApplier.Apply`. On WebGL the fullscreen and resolution rows are inactive. Labels: "LAYAR", "RESOLUSI", "KUALITAS GRAFIS", "VOLUME UTAMA", "MUSIK", "EFEK", "AI DEBUG (F1) SAAT MULAI".
  - `CreditsView` has `MenuList menu` with `back` and `event Action Back`. Layout:
    - Title "KREDIT", subtitle "ETS Gim Cerdas — Razef's Revenge Journey"
    - One row per `Credits.Members`: name left (Cormorant, `text`), NRP right (Cinzel, `brassHi`), dotted divider
    - Footer `Credits.FontCredit` (italic, `muted`)

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void SettingsPrefab_HasRowsInOrder() { /* menu.items labels == [LAYAR, RESOLUSI, KUALITAS GRAFIS, VOLUME UTAMA, MUSIK, EFEK, AI DEBUG (F1) SAAT MULAI, KEMBALI] */ }
  [Test] public void CreditsPrefab_ShowsMembersExactly() { /* collect TMP texts; contains each Credits.Members name and nrp; contains Credits.FontCredit */ }
  [Test] public void HowToPlayPrefab_HasControlsAndLegend() { /* texts contain "WASD", "Space", "F1", "LEGENDA F1", "KEMBALI" */ }
  [Test] public void SettingsView_Bind_WritesThroughAndSaves() { /* instantiate prefab, Bind(new GameSettings(memStore,…)); master.Adjust(-1) → settings.MasterVolume == 0.7 and memStore has razef.vol.master */ }
  ```
- [ ] **Step 2: Run them.** Expected: FAIL.
- [ ] **Step 3: Implement** the views and `UIPagesBuilder.BuildAll()`, then run it.
- [ ] **Step 4: Run the tests.** Expected: PASS. Capture each page standalone (temporary canvas) and Read it.

### Task 5: Main menu scene

**Files:**
- Create: `Assets/_Game/Scripts/UI/MainMenuUI.cs`
- Modify: `Assets/_Game/Editor/Builders/SceneBuilder.cs`. Add `BuildMainMenuScene()`, which writes `Assets/_Game/Scenes/MainMenu.unity` and `Assets/_Game/Prefabs/UI/MainMenuUI.prefab`, and sets Build Settings to `[MainMenu, Game]`.
- Test: `Assets/_Game/Tests/EditMode/MainMenuTests.cs`

**Interfaces:**
- Consumes: Tasks 1–4. `SettingsApplier`, `GameSettings` with `PlayerPrefsSettingsStore`.
- Produces: `MainMenuUI : MonoBehaviour`
  - Fields: `UiTheme theme`, `MenuList homeMenu`, `PageHost pages` (0 home, 1 HowToPlay, 2 Settings, 3 Credits), `HowToPlayView howTo`, `SettingsView settings`, `CreditsView credits`, `CanvasGroup fade`
  - On Awake it loads `GameSettings` (PlayerPrefs) and calls `SettingsApplier.Apply`.
  - Home items: MULAI → fade 0.25 s, then `SceneFlow.LoadGame()`; CARA MAIN → page 1; PENGATURAN → page 2; KREDIT → page 3; KELUAR → quit (inactive on WebGL).
  - `UI/Cancel` on a sub-page → `pages.Back()`.
  - Layout (spec §5.1):
    - full-screen `background` sprite
    - `alchemist` sprite anchored right (height 96%, bottom −2%, right 6%)
    - `fog` at the bottom 38%
    - `MoteField` covering the right 55%
    - Left block at x 7%, y 12%: title "RAZEF'S\nREVENGE" (Cinzel 700, 72 px at 1080p, `brassHi`, spacing 4), sub-title "— JOURNEY —" (Cormorant 600, 26 px, `potion`, spacing 7), divider 70%, menu with Left highlight style (items 36 px, spacing 3)
    - Footer "ETS Gim Cerdas · v0.1 prototype" (italic 22 px `muted`) at bottom-left
    - Sub-pages appear centered over a dark overlay `ink@0.6`.
  - The scene contains a Camera (solid `#050A0B`), an EventSystem with `InputSystemUIInputModule`, and the `MainMenuUI` prefab instance.

- [ ] **Step 1: Write the failing tests.**
  ```csharp
  [Test] public void BuildSettings_MainMenuFirstThenGame() { /* EditorBuildSettings.scenes paths == [.../MainMenu.unity, .../Game.unity], both enabled */ }
  [Test] public void MainMenuPrefab_HomeItemsInOrder() { /* homeMenu.items labels == [MULAI, CARA MAIN, PENGATURAN, KREDIT, KELUAR]; pages.pages.Length == 4 */ }
  [Test] public void MainMenuPrefab_HasSilhouetteAndMotes() { /* an Image uses theme.alchemist; a MoteField exists */ }
  ```
- [ ] **Step 2: Run them.** Expected: FAIL.
- [ ] **Step 3: Implement** `MainMenuUI` and `BuildMainMenuScene()`, then run it.
- [ ] **Step 4: Run the tests.** Expected: PASS.
- [ ] **Step 5: Play check in `MainMenu.unity`:**
  1. Capture `menu-home.png` and compare it with mockup screen 1.
  2. Drive the keyboard by calling `homeMenu` methods. A reflection-free path: `homeMenu.Select(items[2])` then `Activate()`. Expected: the Settings page is shown. Capture it.
  3. `pages.Back()` → home.
  4. Activate MULAI → after 20 frames the active scene is `Game`, and `timeScale` is 1.

  **Review Focus 2:** in Game, open pause (timeScale 0) and call `SceneFlow.LoadMainMenu()`. After stepping, expect `MainMenu` active, `timeScale` 1, and motes moving (their positions change between two captures 30 frames apart).

### Task 6: In-game UI rewrite (GameUI, HUD, MathGate, pause, end screen, prompt)

**Files:**
- Modify: `Assets/_Game/Scripts/UI/GameUI.cs`, `HUDView.cs`, `ChoicePanelView.cs`, `ChoiceCardView.cs`, `EndScreenView.cs`, `PauseMenuView.cs`, `InteractPromptView.cs`
- Modify: `Assets/_Game/Scripts/Core/GameManager.cs`. Load and apply `GameSettings` in Awake, call `SettingsApplier.ApplyDebugOnStart`, and add `void GoToMainMenu()` → `SceneFlow.LoadMainMenu()`.
- Rewrite: `Assets/_Game/Editor/Builders/UIBuilder.cs` (GameUI prefab built with `UIKit`; nested instances of the three page prefabs inside the pause)
- Test: `Assets/_Game/Tests/EditMode/UIPrefabTests.cs` (update)

**Interfaces:**
- Consumes: Tasks 1–5, `ModalStack`, existing `GameManager` events, `StatPreview`, `ChoiceGenerator.Preview`, `EndScreenText`.
- Produces / changes:
  - `PauseMenuView`
    - `Bind(ModalStack, Func<bool> blocked, Action restart, Action mainMenu, Func<string> status)`
    - `void HandleEscape()`, `bool IsOpen`
    - Home `MenuList` items: LANJUTKAN, CARA MAIN, PENGATURAN, ULANG RUN, MENU UTAMA, KELUAR (KELUAR inactive on WebGL)
    - `PageHost` (0 home, 1 HowToPlay, 2 Settings)
    - `HandleEscape`:
      - closed and not blocked → open on home;
      - on a sub-page → `Back()`;
      - on home → close.
    - The status line is refreshed on open: `Level {n} / 5 · {weapon}[ + {buffs, ", "}] · {mm:ss}`, using auto-size (min 14) inside a fixed width.
    - Pause layout: overlay `ink@0.6`, centered panel 44% wide, title "JEDA" (Cinzel 700, spacing 8), divider, items with Center highlight style, status italic `muted`, hint "ESC · KEMBALI" bottom-right.
  - `GameUI.Update`: `Player.Input.PausePressed` → `pauseMenu.HandleEscape()`. The choice and end screens ignore Esc.
  - `ChoicePanelView`
    - Same public API (`Show(ChoiceRequest, PlayerBuild, Action<ChoiceOption>)`, `DebugPick`, `IsOpen`, `Bind(ModalStack)`)
    - New layout per spec §5.3: titles "MATHGATE" / "PILIH SENJATA" (Safe Room when `request.Threat` is empty), sub-title italic, threat row
    - Cards in a centered `HorizontalLayoutGroup`, fixed width 340 at 1080p
    - Keyboard: digits via `Keyboard.current`, arrows via `UiInput.NavigateX` (moving the highlighted card), Submit picks the highlighted card
    - Footer: keep-unarmed button `MenuButtonItem` + hint "[1–4] PILIH · KLIK KARTU"
  - `ChoiceCardView`
    - Fields: `TMP_Text numeral, iconLetter, nameText, kindText, benefitText, tradeoffText, statsText`; `Image frame, glow`
    - `Set(int index, ChoiceOption, PlayerBuild, Action)`, `void SetHighlighted(bool)` (raise 6 px + `panelHighlight` sprite)
    - **Every text is horizontally centered.** Stats are one line per changed stat, `<color=potion|rust>{Label} {Before} → {After}</color>`.
    - Romans I, II, III, IV. `nameText` auto-sizes 18–30. `benefitText` and `tradeoffText` wrap with auto-size 14–20.
    - Kind texts: "SENJATA BARU" and `"BUFF · " + build.Weapon.displayName.ToUpper()`. Benefit for a weapon: "Ganti senjata" (or "Ambil senjata ini" when unarmed). Trade-off for a weapon: "Buff lama hilang" (empty when unarmed).
  - `EndScreenView`
    - `Show(RunSummary, Action retry, Action mainMenu, int levelReached)`
    - Layout per spec §5.4: `vignetteRed` only on Game Over; title GAME OVER (`danger`) or VICTORY (`victory`, Cinzel 900, spacing 10); epitaph `EndScreenText.Pick`; table panel LEVEL / WAKTU / KILL / BUILD; banner when `BareHandRun`
    - Horizontal `MenuList` with COBA LAGI (primary) and MENU UTAMA
  - `GameManager`: the end screen gets `levelReached = Flow.LevelIndex`. `RunSummary` is unchanged.
  - `HUDView` keeps the same data with the new look (spec §5.6): a framed HP bar (`hpFill`, top highlight 30% white@0.15), a "HP" label in Cinzel, a weapon diamond, `LEVEL n / 5` in Cinzel, and `MUSUH · n` in `muted`.
  - `InteractPromptView`: a small framed panel with "[E]" in `potion` and "ALTAR GRIMOIRE" in Cinzel.

- [ ] **Step 1: Write the failing tests.** Update `UIPrefabTests`:
  ```csharp
  [Test] public void GameUIPrefab_HasAllViews() { /* as before + pauseMenu.home items == [LANJUTKAN, CARA MAIN, PENGATURAN, ULANG RUN, MENU UTAMA, KELUAR]; pause pages contain HowToPlayView and SettingsView */ }
  [Test] public void ChoiceCards_AllTextCentered() {
      foreach (var card in ui.choicePanel.cards)
          foreach (var t in card.GetComponentsInChildren<TMPro.TMP_Text>(true))
              Assert.AreEqual(TMPro.HorizontalAlignmentOptions.Center, t.horizontalAlignment, t.name);
  }
  [Test] public void EndScreen_HasRetryAndMainMenu() { /* end screen menu labels == [COBA LAGI, MENU UTAMA] */ }
  ```
  Add `PauseMenuViewTests` (EditMode, prefab instance, memory `ModalStack`):
  ```csharp
  [Test] public void Escape_Layering() { // Review Focus 1
      // HandleEscape → IsOpen, modal open; open page 2 (settings); HandleEscape → page 0 and still open; HandleEscape → closed, modals empty
      // blocked()==true → HandleEscape does nothing
  }
  ```
- [ ] **Step 2: Run them.** Expected: FAIL.
- [ ] **Step 3: Implement** the views, the `UIBuilder` rewrite and the GameManager hooks. Run `UIBuilder.BuildGameUI(true)`.
- [ ] **Step 4: Run the full suite.** Expected: PASS.
- [ ] **Step 5: Play check in `Game.unity`.** Capture each screen and compare it with mockup screens 2–4:
  - HUD in combat
  - Safe Room panel (3 cards + keep button)
  - MathGate (4 cards; arrow-right moves the highlight; Submit picks)
  - Pause home, then Pengaturan, then Esc back to home, then Esc to resume (`timeScale` 1)
  - Game Over, then Victory with the bare-hand banner
  - **Review Focus 5:** equip bow + spread_shot + sniper_string + agility_draw ×2, open pause, and check the status line fits (`textInfo.lineCount == 1`, `isTextOverflowing == false`). End screen build cell: same check. MathGate with the Lightweight Alloy card: the benefit fits (no overflow).
  - MENU UTAMA from pause → MainMenu scene, `timeScale` 1.

  Check the Console: no errors.

### Task 7: Docs, verification, builds

**Files:**
- Modify: `docs/razef-design.md` (§8 UI rewritten to summarize the new screens and point to the spec; §14 how to play mentions the main menu; changelog entry), `CLAUDE.md` (scene flow `MainMenu → Game`, new UI kit / model files, `UiTheme`, `UIArtBuilder` order: `UI Art → Pages → UI → Scenes`)
- Modify: `docs/superpowers/specs/2026-10-14-ui-overhaul-design.md` §5.5: replace "dropdown" with "pemilih ‹ › (stepper)" to match the implementation

- [ ] **Step 1: Run the full suite.** Expected: `RESULT: PASS`, with the count ≥ 181 + the new tests.
- [ ] **Step 2: End-to-end play.**
  1. MainMenu → MULAI → Safe Room pick → L1 clear → MathGate pick → pause → MENU UTAMA → MULAI again.
  2. Expect a single GameManager, a fresh run, and `timeScale` 1.
  3. Settings change (master 0.5) persists across scene loads: read `PlayerPrefs` `razef.vol.master` == 0.5 and `AudioListener.volume` == 0.5.
- [ ] **Step 3: Rebuild Windows and WebGL** (same commands as the previous plan, with scene list `[MainMenu, Game]`). Expected: both Succeeded.
- [ ] **Step 4: Update the docs** as listed.
- [ ] **Step 5: Hand the user the git commands.**
