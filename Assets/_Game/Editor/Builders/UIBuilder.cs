using Razef.Core;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Razef.Editor.UIKit;

namespace Razef.Editor
{
    /// <summary>
    /// Builds the GameUI prefab (spec §5.2–5.6): HUD, interact prompt, MathGate / Safe Room panel, end screen and the
    /// pause menu with the shared Cara Main / Pengaturan pages nested in. Positions are the approved mockup's,
    /// measured at its 912 px preview width and scaled ×2.105 to the 1920×1080 reference canvas.
    /// </summary>
    public static class UIBuilder
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/UI/GameUI.prefab";

        static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        static readonly Vector2 Center = new Vector2(0.5f, 0.5f);
        static readonly Color Dim72 = new Color(3 / 255f, 7 / 255f, 8 / 255f, CssDim(0.72f));
        static readonly Color CardName = UiTheme.Hex(0xF0DCA2);

        [MenuItem("Razef/Build/UI")]
        static void BuildMenu() => BuildGameUI(true);

        public static void BuildGameUI(bool overwrite)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) { Assign(); return; }
            var t = UiTheme.Load();
            if (t == null) { UIArtBuilder.BuildAll(); t = UiTheme.Load(); }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(UIPagesBuilder.SettingsPath) == null) UIPagesBuilder.BuildAll();

            BuilderUtil.EnsureFolder("Assets/_Game/Prefabs/UI");
            BuilderUtil.InScratchScene(() =>
            {
                var root = new GameObject("GameUI", typeof(RectTransform));
                var canvas = root.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 10;
                var scaler = root.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);
                scaler.matchWidthOrHeight = 0.5f;
                root.AddComponent<GraphicRaycaster>();
                var ui = root.AddComponent<GameUI>();

                ui.hud = BuildHud(t, root.transform);
                ui.interactPrompt = BuildPrompt(t, root.transform);
                ui.choicePanel = BuildChoicePanel(t, root.transform);
                ui.endScreen = BuildEndScreen(t, root.transform);
                ui.pauseMenu = BuildPauseMenu(t, root.transform);

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                Object.DestroyImmediate(root);
            });
            Assign();
        }

        static void Assign()
        {
            var config = AssetDatabase.LoadAssetAtPath<GameConfig>("Assets/_Game/Data/GameConfig.asset");
            if (config == null) return;
            config.uiPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            EditorUtility.SetDirty(config);
            AssetDatabase.SaveAssets();
        }

        static TextMeshProUGUI Line(UiTheme t, Transform parent, string name, string text, TMP_FontAsset font, float size, Color color,
            Vector2 anchor, Vector2 pos, Vector2 box, float spacing = 0f, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var tmp = Text(t, parent, name, text, font, size, color, align, spacing);
            Place(tmp.gameObject, anchor, pos, box, new Vector2(anchor.x, anchor.y));
            return tmp;
        }

        // ---------- HUD ----------

        static HUDView BuildHud(UiTheme t, Transform parent)
        {
            var go = Rect("HUD", parent, Vector2.zero, Vector2.one);
            var hud = go.AddComponent<HUDView>();

            // Top-left: HP, dodge, weapon, buffs in one glass panel that grows with the buff list.
            var panel = Panel(t, go.transform, "Status", studs: false);
            panel.raycastTarget = false;
            Place(panel.gameObject, new Vector2(0f, 1f), new Vector2(28f, -28f), new Vector2(460f, 0f));
            var column = Column(panel.gameObject, 10f, TextAnchor.UpperLeft);
            column.padding = new RectOffset(20, 20, 18, 18);
            panel.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var hpRow = Rect("HP", panel.transform, Vector2.zero, Vector2.one);
            Size(hpRow, 32f);
            Backdrop(hpRow.transform, "Track", t.white, UiTheme.WithAlpha(t.ink, 0.9f));
            var fill = Img(hpRow.transform, "Fill", t.white, t.hpFill);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.one;
            fill.rectTransform.offsetMin = new Vector2(2f, 2f);
            fill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            var shine = Img(fill.transform, "Highlight", t.white, new Color(1f, 1f, 1f, 0.15f));
            shine.rectTransform.anchorMin = new Vector2(0f, 0.7f);
            shine.rectTransform.anchorMax = Vector2.one;
            shine.rectTransform.offsetMin = shine.rectTransform.offsetMax = Vector2.zero;
            hud.hpFill = fill.rectTransform;
            Frame(t, hpRow.transform, t.brass);
            var hpLabel = Text(t, hpRow.transform, "Label", "HP", t.titleFont, 18f, t.brassHi, TextAlignmentOptions.MidlineLeft, 10f);
            Inset(hpLabel.rectTransform, 12f, 0f, 12f, 0f);
            hud.hpText = Text(t, hpRow.transform, "Value", "100 / 100", t.titleFont, 18f, t.text, TextAlignmentOptions.MidlineRight);
            Inset(hud.hpText.rectTransform, 12f, 0f, 12f, 0f);

            var dodgeRow = Rect("Dodge", panel.transform, Vector2.zero, Vector2.one);
            Size(dodgeRow, 6f);
            Backdrop(dodgeRow.transform, "Track", t.white, UiTheme.WithAlpha(t.brass, 0.3f));
            var dodge = Img(dodgeRow.transform, "Fill", t.white, t.potion);
            dodge.rectTransform.anchorMin = Vector2.zero;
            dodge.rectTransform.anchorMax = Vector2.one;
            dodge.rectTransform.offsetMin = dodge.rectTransform.offsetMax = Vector2.zero;
            hud.dodgeFill = dodge.rectTransform;

            var weaponRow = Rect("Weapon", panel.transform, Vector2.zero, Vector2.one);
            Size(weaponRow, 38f);
            hud.weaponSwatch = Diamond(t, weaponRow.transform, 18f, t.brass);
            Place(hud.weaponSwatch.gameObject, new Vector2(0f, 0.5f), new Vector2(2f, 0f), new Vector2(18f, 18f), new Vector2(0f, 0.5f));
            hud.weaponText = Text(t, weaponRow.transform, "Name", "Tinju", t.titleFont, 26f, t.brassHi, TextAlignmentOptions.MidlineLeft, 4f);
            Inset(hud.weaponText.rectTransform, 32f, 0f, 0f, 0f);

            hud.buffsText = Text(t, panel.transform, "Buffs", "", t.bodyFont, 23f, t.text, TextAlignmentOptions.TopLeft);
            hud.buffsText.lineSpacing = -6f;

            // Top-right: level and enemies left.
            var info = Panel(t, go.transform, "Level", studs: false);
            info.raycastTarget = false;
            Place(info.gameObject, new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(320f, 96f), new Vector2(1f, 1f));
            hud.levelText = Line(t, info.transform, "LevelText", "SAFE ROOM", t.titleFont, 28f, t.brassHi, TopCenter, new Vector2(0f, -14f), new Vector2(300f, 40f), 10f);
            hud.enemiesText = Line(t, info.transform, "Enemies", "MUSUH · 0", t.bodyFont, 22f, t.muted, TopCenter, new Vector2(0f, -54f), new Vector2(300f, 30f), 20f);
            return hud;
        }

        static InteractPromptView BuildPrompt(UiTheme t, Transform parent)
        {
            var go = Rect("InteractPrompt", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<InteractPromptView>();
            var box = Panel(t, go.transform, "Box");
            box.raycastTarget = false;
            Place(box.gameObject, BottomCenter, new Vector2(0f, 150f), new Vector2(460f, 64f), BottomCenter);
            view.root = box.gameObject;
            view.label = Text(t, box.transform, "Label", $"<color=#{ColorUtility.ToHtmlStringRGB(t.potion)}>[E]</color>   ALTAR GRIMOIRE",
                t.titleFont, 24f, t.brassHi, TextAlignmentOptions.Center, 12f);
            Stretch(view.label.rectTransform);
            box.gameObject.SetActive(false);
            return view;
        }

        // ---------- MathGate / Safe Room ----------

        static ChoicePanelView BuildChoicePanel(UiTheme t, Transform parent)
        {
            var go = Rect("ChoicePanel", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<ChoicePanelView>();
            view.theme = t;
            var overlay = Backdrop(go.transform, "Root", t.white, Dim72, raycast: true);
            view.root = overlay.gameObject;

            var panel = Panel(t, overlay.transform, "Panel");
            Inset(panel.rectTransform, 77f, 65f, 77f, 76f);

            view.titleText = Line(t, panel.transform, "Title", ChoicePanelView.MathGateTitle, t.titleFont, 42f, t.brassHi, TopCenter, new Vector2(0f, -26f), new Vector2(1400f, 56f), 30f);
            view.subtitleText = Line(t, panel.transform, "Subtitle", ChoicePanelView.MathGateSubtitle, t.italicFont, 25f, t.muted, TopCenter, new Vector2(0f, -84f), new Vector2(1400f, 36f));
            view.threatText = Line(t, panel.transform, "Threat", "", t.bodyFont, 23f, t.text, TopCenter, new Vector2(0f, -124f), new Vector2(1640f, 36f), 14f);
            view.threatText.fontStyle = FontStyles.UpperCase;
            view.threatText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(view.threatText, 15f);

            // Stretches with the panel; cards shrink from 392 toward 300 px when four don't fit (4:3, 5:4 screens).
            var row = Rect("Cards", panel.transform, Vector2.zero, Vector2.one);
            var rowRt = (RectTransform)row.transform;
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = TopCenter;
            rowRt.offsetMin = new Vector2(40f, -171f - 640f);
            rowRt.offsetMax = new Vector2(-40f, -171f);
            var h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18f;
            h.childAlignment = TextAnchor.UpperCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            view.cards = new ChoiceCardView[4];
            for (int i = 0; i < 4; i++) view.cards[i] = BuildCard(t, row.transform, i);

            view.keepUnarmedButton = MenuButton(t, panel.transform, "TETAP TANGAN KOSONG", MenuStyle.Center, 28f, 52f);
            Place(view.keepUnarmedButton.gameObject, BottomCenter, new Vector2(0f, 62f), new Vector2(560f, 52f), BottomCenter);
            var hint = Line(t, panel.transform, "Hint", "[1–4] Pilih · Klik kartu", t.bodyFont, 21f, t.muted, BottomCenter, new Vector2(0f, 20f), new Vector2(800f, 32f), 20f);
            hint.fontStyle = FontStyles.UpperCase;

            overlay.gameObject.SetActive(false);
            return view;
        }

        static ChoiceCardView BuildCard(UiTheme t, Transform parent, int index)
        {
            var go = new GameObject($"Card{index + 1}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Size(go, 640f, 392f).minWidth = 300f;
            var card = go.AddComponent<ChoiceCardView>();
            card.theme = t;

            var body = (RectTransform)Rect("Body", go.transform, Vector2.zero, Vector2.one).transform;
            card.body = body;
            card.glow = Img(body, "Glow", t.mote, UiTheme.WithAlpha(t.potion, 0.22f * LinearGlow));
            card.glow.type = Image.Type.Sliced;
            card.glow.pixelsPerUnitMultiplier = 0.3f;
            Inset(card.glow.rectTransform, -24f, -24f, -24f, -24f);
            card.glow.enabled = false;
            card.frame = Img(body, "Frame", t.panel, Color.white, raycast: true);
            card.frame.type = Image.Type.Sliced;
            Stretch(card.frame.rectTransform);

            const float w = 352f;
            card.numeral = Line(t, body, "Numeral", RunText.Roman(index), t.titleFont, 22f, t.potion, TopCenter, new Vector2(0f, -18f), new Vector2(w, 30f), 20f);

            var icon = (RectTransform)Rect("Icon", body, Vector2.zero, Vector2.one).transform;
            Place(icon.gameObject, TopCenter, new Vector2(0f, -92f), new Vector2(66f, 66f), Center);
            var outer = Diamond(t, icon, 66f, t.brass);
            Place(outer.gameObject, Center, Vector2.zero, new Vector2(66f, 66f), Center);
            var inner = Diamond(t, icon, 61f, UiTheme.WithAlpha(t.glass, 1f));
            Place(inner.gameObject, Center, Vector2.zero, new Vector2(61f, 61f), Center);
            card.iconLetter = Text(t, icon, "Letter", "T", t.titleFont, 26f, t.brassHi, TextAlignmentOptions.Center);
            Stretch(card.iconLetter.rectTransform);

            card.nameText = Line(t, body, "Name", "Nama", t.titleFont, 28f, CardName, TopCenter, new Vector2(0f, -140f), new Vector2(w, 44f), 4f);
            card.nameText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.nameText, 18f);
            card.kindText = Line(t, body, "Kind", "SENJATA BARU", t.bodyFont, 19f, t.muted, TopCenter, new Vector2(0f, -184f), new Vector2(w, 28f), 30f);
            card.kindText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.kindText, 14f);
            card.benefitText = Line(t, body, "Benefit", "", t.bodyFont, 23f, t.text, TopCenter, new Vector2(0f, -214f), new Vector2(340f, 52f));
            AutoSize(card.benefitText, 16f);
            card.tradeoffText = Line(t, body, "Tradeoff", "", t.bodyFont, 23f, t.rust, TopCenter, new Vector2(0f, -266f), new Vector2(340f, 52f));
            AutoSize(card.tradeoffText, 16f);
            var rule = Divider(t, body, 300f);
            Place(rule.gameObject, TopCenter, new Vector2(0f, -334f), new Vector2(300f, 14f), Center);
            card.statsText = Line(t, body, "Stats", "", t.bodyFont, 23f, t.text, TopCenter, new Vector2(0f, -356f), new Vector2(w, 250f), 0f, TextAlignmentOptions.Top);
            card.statsText.lineSpacing = 8f;
            AutoSize(card.statsText, 15f);

            // Text boxes follow the card's width (it can shrink), keeping their side margins.
            foreach (var (text, inset) in new (TMP_Text, float)[] { (card.numeral, 20f), (card.nameText, 20f), (card.kindText, 20f),
                         (card.benefitText, 26f), (card.tradeoffText, 26f), (card.statsText, 20f) })
                StretchX((RectTransform)text.transform, inset);
            StretchX(rule, 46f);
            return card;
        }

        /// <summary>Keeps vertical placement, stretches horizontally to the parent minus <paramref name="inset"/> per side.</summary>
        static void StretchX(RectTransform rt, float inset)
        {
            rt.anchorMin = new Vector2(0f, rt.anchorMin.y);
            rt.anchorMax = new Vector2(1f, rt.anchorMax.y);
            rt.sizeDelta = new Vector2(-2f * inset, rt.sizeDelta.y);
            rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
        }

        // ---------- Game Over / Victory ----------

        static EndScreenView BuildEndScreen(UiTheme t, Transform parent)
        {
            var go = Rect("EndScreen", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<EndScreenView>();
            view.theme = t;
            var overlay = Backdrop(go.transform, "Root", t.white, UiTheme.WithAlpha(t.ink, CssDim(0.8f)), raycast: true);
            view.root = overlay.gameObject;
            view.vignette = Backdrop(overlay.transform, "Vignette", t.vignetteRed, Color.white);

            var column = Rect("Column", overlay.transform, Center, Center);
            Place(column, Center, Vector2.zero, new Vector2(1400f, 0f), Center);
            var v = Column(column, 10f, TextAnchor.UpperCenter);
            v.childControlWidth = false;
            v.childForceExpandWidth = false;
            column.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var titleBox = Rect("TitleBox", column.transform, Center, Center);
            ((RectTransform)titleBox.transform).sizeDelta = new Vector2(1400f, 120f);
            Size(titleBox, 120f);
            view.titleGlow = Img(titleBox.transform, "Glow", t.mote, UiTheme.WithAlpha(t.danger, 0.16f));
            Place(view.titleGlow.gameObject, Center, Vector2.zero, new Vector2(1100f, 240f), Center);
            view.titleText = Text(t, titleBox.transform, "Title", EndScreenView.GameOverTitle, t.titleHeavyFont, 84f, t.danger, TextAlignmentOptions.Center, 25f);
            view.titleText.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(view.titleText.rectTransform);

            var banner = Text(t, column.transform, "BareHandBanner", "Razef Bare-Hand Run!", t.titleFont, 30f, t.potion, TextAlignmentOptions.Center, 10f);
            banner.rectTransform.sizeDelta = new Vector2(1400f, 44f);
            Size(banner.gameObject, 44f);
            view.bareHandBanner = banner.gameObject;

            view.epitaphText = Text(t, column.transform, "Epitaph", "", t.italicFont, 27f, t.muted, TextAlignmentOptions.Center);
            view.epitaphText.rectTransform.sizeDelta = new Vector2(1400f, 44f);
            Size(view.epitaphText.gameObject, 44f);

            Size(Rect("Gap", column.transform, Center, Center), 12f);

            var table = Panel(t, column.transform, "Table");
            table.rectTransform.sizeDelta = new Vector2(620f, 226f);
            Size(table.gameObject, 226f);
            view.levelValue = TableRow(t, table.transform, "LEVEL", 0);
            view.timeValue = TableRow(t, table.transform, "WAKTU", 1);
            view.killValue = TableRow(t, table.transform, "KILL", 2);
            view.buildValue = TableRow(t, table.transform, "BUILD", 3);
            view.buildValue.rectTransform.sizeDelta = new Vector2(410f, 60f);
            view.buildValue.textWrappingMode = TextWrappingModes.Normal;
            AutoSize(view.buildValue, 16f);

            Size(Rect("Gap", column.transform, Center, Center), 20f);

            var buttons = Rect("Buttons", column.transform, Center, Center);
            ((RectTransform)buttons.transform).sizeDelta = new Vector2(600f, 64f);
            Size(buttons, 64f);
            var hb = buttons.AddComponent<HorizontalLayoutGroup>();
            hb.spacing = 20f;
            hb.childAlignment = TextAnchor.MiddleCenter;
            hb.childControlWidth = hb.childControlHeight = true;
            hb.childForceExpandWidth = hb.childForceExpandHeight = false;
            view.retryItem = ActionButton(t, buttons.transform, "COBA LAGI", true, 262f);
            view.mainMenuItem = ActionButton(t, buttons.transform, "MENU UTAMA", false, 300f);
            view.menu = MakeList(buttons, true, new MenuItemView[] { view.retryItem, view.mainMenuItem });

            overlay.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Label (muted caps) on the left, value on the right; returns the value text.</summary>
        static TextMeshProUGUI TableRow(UiTheme t, Transform table, string label, int row)
        {
            float y = -24f - row * 46f;
            var l = Text(t, table, label, label, t.bodyFont, 21f, t.muted, TextAlignmentOptions.MidlineLeft, 20f);
            Place(l.gameObject, new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(150f, 42f));
            var value = Text(t, table, label + " Value", "", t.bodyFont, 27f, t.text, TextAlignmentOptions.MidlineRight);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            Place(value.gameObject, new Vector2(1f, 1f), new Vector2(-40f, y), new Vector2(410f, 42f), new Vector2(1f, 1f));
            return value;
        }

        // ---------- Pause ----------

        static PauseMenuView BuildPauseMenu(UiTheme t, Transform parent)
        {
            var go = Rect("PauseMenu", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<PauseMenuView>();
            var overlay = Backdrop(go.transform, "Root", t.white, UiTheme.WithAlpha(t.ink, CssDim(0.6f)), raycast: true);
            view.root = overlay.gameObject;

            var home = Rect("Home", overlay.transform, Vector2.zero, Vector2.one);
            var homeGroup = home.AddComponent<CanvasGroup>();
            var panel = Panel(t, home.transform, "Panel");
            Place(panel.gameObject, Center, Vector2.zero, new Vector2(845f, 548f), Center);
            Line(t, panel.transform, "Title", "JEDA", t.titleFont, 46f, t.brassHi, TopCenter, new Vector2(0f, -33f), new Vector2(700f, 60f), 36f);
            var rule = Divider(t, panel.transform, 590f);
            Place(rule.gameObject, TopCenter, new Vector2(0f, -118f), new Vector2(590f, 14f), Center);

            var menu = Rect("Menu", panel.transform, Vector2.zero, Vector2.one);
            Place(menu, TopCenter, new Vector2(0f, -149f), new Vector2(700f, 6 * 52f), TopCenter);
            Column(menu, 0f);
            view.resumeItem = MenuButton(t, menu.transform, "LANJUTKAN", MenuStyle.Center, 29f, 52f);
            view.howToItem = MenuButton(t, menu.transform, "CARA MAIN", MenuStyle.Center, 29f, 52f);
            view.settingsItem = MenuButton(t, menu.transform, "PENGATURAN", MenuStyle.Center, 29f, 52f);
            view.restartItem = MenuButton(t, menu.transform, "ULANG RUN", MenuStyle.Center, 29f, 52f);
            view.mainMenuItem = MenuButton(t, menu.transform, "MENU UTAMA", MenuStyle.Center, 29f, 52f);
            view.quitItem = MenuButton(t, menu.transform, "KELUAR", MenuStyle.Center, 29f, 52f);
            view.homeMenu = MakeList(home, false, new MenuItemView[]
                { view.resumeItem, view.howToItem, view.settingsItem, view.restartItem, view.mainMenuItem, view.quitItem });

            view.statusText = Line(t, panel.transform, "Status", "", t.italicFont, 23f, t.muted, BottomCenter, new Vector2(0f, 30f), new Vector2(765f, 36f));
            view.statusText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(view.statusText, 14f);

            var hint = Line(t, overlay.transform, "Hint", "Esc · Kembali", t.bodyFont, 21f, t.muted, new Vector2(1f, 0f), new Vector2(-84f, 52f), new Vector2(400f, 30f), 20f, TextAlignmentOptions.BottomRight);
            hint.fontStyle = FontStyles.UpperCase;

            view.howTo = NestedPage<HowToPlayView>(overlay.transform, UIPagesBuilder.HowToPlayPath);
            view.settings = NestedPage<SettingsView>(overlay.transform, UIPagesBuilder.SettingsPath);
            view.pages = overlay.gameObject.AddComponent<PageHost>();
            view.pages.pages = new[] { homeGroup, view.howTo.GetComponent<CanvasGroup>(), view.settings.GetComponent<CanvasGroup>() };

            overlay.gameObject.SetActive(false);
            return view;
        }

        static T NestedPage<T>(Transform parent, string path) where T : MenuPageView
        {
            var page = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path), parent);
            Stretch((RectTransform)page.transform);
            page.GetComponent<CanvasGroup>().alpha = 0f;
            page.SetActive(false);
            return page.GetComponent<T>();
        }
    }
}
