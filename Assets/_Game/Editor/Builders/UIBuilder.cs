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

        const float CardHeight = 624f;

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

                ui.hitFeedback = BuildHitFeedback(t, root.transform); // first: the HUD draws on top of the red edge
                ui.hud = BuildHud(t, root.transform);
                ui.hitMarker = BuildHitMarker(t, ui.hud.crosshair.transform);
                ui.interactPrompt = BuildPrompt(t, root.transform);
                ui.choicePanel = BuildChoicePanel(t, root.transform);
                ui.inventory = BuildInventory(t, root.transform);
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

        // ---------- Hit feedback ----------

        /// <summary>Spec 2026-12-01 §3.1: full-screen red vignette and four direction diamonds on a ring round the crosshair.</summary>
        static HitFeedbackView BuildHitFeedback(UiTheme t, Transform parent)
        {
            var go = Rect("HitFeedback", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<HitFeedbackView>();
            view.vignette = Backdrop(go.transform, "Vignette", t.vignetteRed, Color.white);
            view.vignette.raycastTarget = false;
            var ring = Rect("Ring", go.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            ((RectTransform)ring.transform).sizeDelta = Vector2.zero;
            view.indicators = new RectTransform[4];
            for (int i = 0; i < view.indicators.Length; i++)
            {
                var d = Diamond(t, ring.transform, 22f, t.danger);
                d.name = "Direction" + i;
                d.raycastTarget = false;
                d.rectTransform.sizeDelta = new Vector2(22f, 40f);
                d.rectTransform.anchorMin = d.rectTransform.anchorMax = d.rectTransform.pivot = new Vector2(0.5f, 0.5f);
                view.indicators[i] = d.rectTransform;
            }
            return view;
        }

        // ---------- HUD ----------

        /// <summary>Spec 2026-12-08 konfirmasi kena §3.2: four short ticks on the diagonals round the crosshair (an X with
        /// the centre left open), pale for a hit and red for a kill. Under the crosshair, so a menu hides it too.</summary>
        static HitMarkerView BuildHitMarker(UiTheme t, Transform crosshair)
        {
            var go = Rect("HitMarker", crosshair, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            ((RectTransform)go.transform).sizeDelta = Vector2.zero;
            var view = go.AddComponent<HitMarkerView>();
            view.ticks = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                float angle = 45f + 90f * i; // clockwise from up: NE, SE, SW, NW
                float rad = angle * Mathf.Deg2Rad;
                var tick = Img(go.transform, "Tick", null, t.menuOn);
                tick.raycastTarget = false;
                var rt = tick.rectTransform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                rt.sizeDelta = new Vector2(3f, 10f);
                rt.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * 16f;
                rt.localRotation = Quaternion.Euler(0f, 0f, -angle);
                // Dark rim, like the crosshair's dark diamond: the pale tick reads on pale stone and on an enemy's
                // white hit flash. Fades with the tick (useGraphicAlpha).
                var rim = tick.gameObject.AddComponent<Outline>();
                rim.effectColor = new Color(0f, 0f, 0f, 0.6f);
                rim.effectDistance = new Vector2(1.2f, -1.2f);
                rim.useGraphicAlpha = true;
                view.ticks[i] = tick;
            }
            view.normalColor = t.menuOn;
            view.killColor = t.danger;
            return view;
        }

        static HUDView BuildHud(UiTheme t, Transform parent)
        {
            var go = Rect("HUD", parent, Vector2.zero, Vector2.one);
            var hud = go.AddComponent<HUDView>();

            // Over-the-shoulder aim (spec 2026-11-17 §3.6): a small brass diamond at the exact centre, on a dark diamond so
            // it reads against the pale stone floor.
            var crosshair = Diamond(t, go.transform, 20f, new Color(0f, 0f, 0f, 0.55f));
            crosshair.name = "Crosshair";
            crosshair.raycastTarget = false;
            Place(crosshair.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20f, 20f), new Vector2(0.5f, 0.5f));
            var core = Diamond(t, crosshair.transform, 12f, t.brassHi);
            core.name = "Core";
            core.raycastTarget = false;
            Place(core.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f), new Vector2(0.5f, 0.5f));
            hud.crosshair = crosshair.gameObject;

            // The bow's draw ring (spec 2026-12-11 §1.2): a faint full track and a radial fill on top, hidden until drawing.
            hud.drawRingTrack = Img(crosshair.transform, "DrawRingTrack", t.ring, UiTheme.WithAlpha(t.ink, 0.6f));
            hud.drawRingTrack.raycastTarget = false;
            Place(hud.drawRingTrack.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), new Vector2(0.5f, 0.5f));
            hud.drawRing = Img(crosshair.transform, "DrawRing", t.ring, t.brass);
            hud.drawRing.raycastTarget = false;
            hud.drawRing.type = Image.Type.Filled;
            hud.drawRing.fillMethod = Image.FillMethod.Radial360;
            hud.drawRing.fillOrigin = (int)Image.Origin360.Top;
            hud.drawRing.fillClockwise = true;
            hud.drawRing.fillAmount = 0f;
            hud.drawRingColor = t.brassHi;
            hud.drawRingFullColor = t.goldHi;
            Place(hud.drawRing.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(56f, 56f), new Vector2(0.5f, 0.5f));
            hud.drawRingTrack.gameObject.SetActive(false);
            hud.drawRing.gameObject.SetActive(false);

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

            // Block stamina (spec 2026-12-11 §2): a thin bright bar under the dodge bar, faded out when full.
            var staminaRow = Rect("Stamina", panel.transform, Vector2.zero, Vector2.one);
            Size(staminaRow, 6f);
            Backdrop(staminaRow.transform, "Track", t.white, UiTheme.WithAlpha(t.brass, 0.3f));
            var stamina = Img(staminaRow.transform, "Fill", t.white, t.brassHi);
            stamina.rectTransform.anchorMin = Vector2.zero;
            stamina.rectTransform.anchorMax = Vector2.one;
            stamina.rectTransform.offsetMin = stamina.rectTransform.offsetMax = Vector2.zero;
            hud.staminaFill = stamina.rectTransform;
            hud.staminaGroup = staminaRow.gameObject.AddComponent<CanvasGroup>();
            hud.staminaGroup.alpha = 0f;
            hud.staminaGroup.interactable = hud.staminaGroup.blocksRaycasts = false;

            var weaponRow = Rect("Weapon", panel.transform, Vector2.zero, Vector2.one);
            Size(weaponRow, 52f);
            hud.weaponSwatch = Diamond(t, weaponRow.transform, 18f, t.brass);
            Place(hud.weaponSwatch.gameObject, new Vector2(0f, 0.5f), new Vector2(15f, 0f), new Vector2(18f, 18f), new Vector2(0f, 0.5f));
            hud.weaponIcon = Img(weaponRow.transform, "Icon", null, Color.white);
            hud.weaponIcon.preserveAspect = true;
            Place(hud.weaponIcon.gameObject, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(48f, 48f), new Vector2(0f, 0.5f));
            hud.weaponIcon.gameObject.SetActive(false);
            hud.weaponText = Text(t, weaponRow.transform, "Name", "Tinju", t.titleFont, 26f, t.brassHi, TextAlignmentOptions.MidlineLeft, 4f);
            Inset(hud.weaponText.rectTransform, 60f, 0f, 0f, 0f);

            hud.buffsText = Text(t, panel.transform, "Buffs", "", t.bodyFont, 23f, t.text, TextAlignmentOptions.TopLeft);
            hud.buffsText.lineSpacing = -6f;

            // The reserve weapon and its swap key (spec 2026-12-09 slot senjata), hidden without one.
            hud.reserveText = Text(t, panel.transform, "Reserve", "", t.bodyFont, 21f, t.muted, TextAlignmentOptions.TopLeft);
            hud.reserveText.gameObject.SetActive(false);

            // Top-right: level and enemies left.
            var info = Panel(t, go.transform, "Level", studs: false);
            info.raycastTarget = false;
            Place(info.gameObject, new Vector2(1f, 1f), new Vector2(-28f, -28f), new Vector2(320f, 96f), new Vector2(1f, 1f));
            hud.levelText = Line(t, info.transform, "LevelText", "SAFE ROOM", t.titleFont, 28f, t.brassHi, TopCenter, new Vector2(0f, -14f), new Vector2(300f, 40f), 10f);
            hud.enemiesText = Line(t, info.transform, "Enemies", "MUSUH · 0", t.bodyFont, 22f, t.muted, TopCenter, new Vector2(0f, -54f), new Vector2(300f, 30f), 20f);

            // Bottom centre: the boss bar (design doc §18), hidden until a boss fight.
            var boss = Panel(t, go.transform, "Boss", studs: true);
            boss.raycastTarget = false;
            Place(boss.gameObject, new Vector2(0.5f, 0f), new Vector2(0f, 34f), new Vector2(820f, 92f), new Vector2(0.5f, 0f));
            hud.bossPanel = boss.gameObject;
            hud.bossName = Line(t, boss.transform, "Name", IdText("enemy.dragon.name"), t.titleFont, 24f, t.brassHi, TopCenter, new Vector2(0f, -10f), new Vector2(780f, 32f), 14f);
            var bar = Rect("Bar", boss.transform, Vector2.zero, Vector2.one);
            Place(bar, new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(760f, 26f), new Vector2(0.5f, 0f));
            Backdrop(bar.transform, "Track", t.white, UiTheme.WithAlpha(t.ink, 0.9f));
            var bossFill = Img(bar.transform, "Fill", t.white, t.danger);
            bossFill.rectTransform.anchorMin = Vector2.zero;
            bossFill.rectTransform.anchorMax = Vector2.one;
            bossFill.rectTransform.offsetMin = new Vector2(2f, 2f);
            bossFill.rectTransform.offsetMax = new Vector2(-2f, -2f);
            hud.bossFill = bossFill.rectTransform;
            Frame(t, bar.transform, t.brass);
            boss.gameObject.SetActive(false);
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
            view.label = Localize(Text(t, box.transform, "Label", "", t.titleFont, 24f, t.brassHi, TextAlignmentOptions.Center, 12f),
                "prompt.altar", format: $"<color=#{ColorUtility.ToHtmlStringRGB(t.potion)}>[E]</color>   {{0}}");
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

            view.titleText = Line(t, panel.transform, "Title", IdText("choice.mathgate.title"), t.titleFont, 42f, t.brassHi, TopCenter, new Vector2(0f, -26f), new Vector2(1400f, 56f), 30f);
            // Narration (spec §4.1): up to two lines, shrinking to 18 px before it would overflow.
            view.subtitleText = Line(t, panel.transform, "Subtitle", IdText("choice.mathgate.subtitle"), t.italicFont, 25f, t.muted, TopCenter, new Vector2(0f, -82f), new Vector2(1400f, 62f));
            AutoSize(view.subtitleText, 18f);
            view.threatText = Line(t, panel.transform, "Threat", "", t.bodyFont, 23f, t.text, TopCenter, new Vector2(0f, -150f), new Vector2(1640f, 36f), 14f);
            view.threatText.fontStyle = FontStyles.UpperCase;
            view.threatText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(view.threatText, 15f);

            // Stretches with the panel; cards shrink from 392 toward 300 px when four don't fit (4:3, 5:4 screens).
            var row = Rect("Cards", panel.transform, Vector2.zero, Vector2.one);
            var rowRt = (RectTransform)row.transform;
            rowRt.anchorMin = new Vector2(0f, 1f);
            rowRt.anchorMax = new Vector2(1f, 1f);
            rowRt.pivot = TopCenter;
            rowRt.offsetMin = new Vector2(40f, -196f - CardHeight);
            rowRt.offsetMax = new Vector2(-40f, -196f);
            var h = row.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18f;
            h.childAlignment = TextAnchor.UpperCenter;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            view.cards = new ChoiceCardView[4];
            for (int i = 0; i < 4; i++) view.cards[i] = BuildCard(t, row.transform, i);

            view.keepUnarmedButton = MenuButton(t, panel.transform, "choice.keep", MenuStyle.Center, 28f, 52f);
            Place(view.keepUnarmedButton.gameObject, BottomCenter, new Vector2(0f, 62f), new Vector2(560f, 52f), BottomCenter);
            var hint = Localize(Line(t, panel.transform, "Hint", "", t.bodyFont, 21f, t.muted, BottomCenter, new Vector2(0f, 20f), new Vector2(800f, 32f), 20f), "choice.hint");
            hint.fontStyle = FontStyles.UpperCase;

            overlay.gameObject.SetActive(false);
            return view;
        }

        static ChoiceCardView BuildCard(UiTheme t, Transform parent, int index)
        {
            var go = new GameObject($"Card{index + 1}", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            Size(go, CardHeight, 392f).minWidth = 300f;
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
            card.numeral = Line(t, body, "Numeral", RunText.Roman(index), t.titleFont, 22f, t.potion, TopCenter, new Vector2(0f, -14f), new Vector2(w, 28f), 20f);

            var icon = (RectTransform)Rect("Icon", body, Vector2.zero, Vector2.one).transform;
            Place(icon.gameObject, TopCenter, new Vector2(0f, -106f), new Vector2(160f, 160f), Center);

            // Diamond frame using the exact same 9-sliced panel technique as the card's outer frame (never pixelates)
            var diamondBox = Img(icon, "DiamondFrame", t.panel, Color.white, raycast: false);
            diamondBox.type = Image.Type.Sliced;
            Place(diamondBox.gameObject, Center, Vector2.zero, new Vector2(106f, 106f), Center);
            diamondBox.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            card.diamondFrame = diamondBox;

            card.iconLetter = Text(t, icon, "Letter", "T", t.titleFont, 48f, t.brassHi, TextAlignmentOptions.Center);
            Stretch(card.iconLetter.rectTransform);

            var img = Img(icon, "Image", null, Color.white, raycast: false);
            Place(img.gameObject, Center, Vector2.zero, new Vector2(160f, 160f), Center);
            img.preserveAspect = true;
            img.gameObject.SetActive(false);
            card.iconImage = img;

            card.nameText = Line(t, body, "Name", "Nama", t.titleFont, 28f, CardName, TopCenter, new Vector2(0f, -206f), new Vector2(w, 40f), 4f);
            card.nameText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.nameText, 18f);
            card.kindText = Line(t, body, "Kind", IdText("card.newweapon"), t.bodyFont, 19f, t.muted, TopCenter, new Vector2(0f, -236f), new Vector2(w, 26f), 30f);
            card.kindText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.kindText, 14f);
            card.benefitText = Line(t, body, "Benefit", "", t.bodyFont, 22f, t.text, TopCenter, new Vector2(0f, -264f), new Vector2(340f, 40f));
            AutoSize(card.benefitText, 16f);
            card.tradeoffText = Line(t, body, "Tradeoff", "", t.bodyFont, 22f, t.rust, TopCenter, new Vector2(0f, -298f), new Vector2(340f, 40f));
            AutoSize(card.tradeoffText, 16f);
            var rule = Divider(t, body, 300f);
            Place(rule.gameObject, TopCenter, new Vector2(0f, -332f), new Vector2(300f, 14f), Center);
            card.statsText = Line(t, body, "Stats", "", t.bodyFont, 23f, t.text, TopCenter, new Vector2(0f, -352f), new Vector2(w, 240f), 0f, TextAlignmentOptions.Top);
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

            var gameOver = Rect("GameOver", overlay.transform, Vector2.zero, Vector2.one);
            view.gameOverLayout = gameOver;
            view.vignette = Backdrop(gameOver.transform, "Vignette", t.vignetteRed, Color.white);

            var column = Rect("Column", gameOver.transform, Center, Center);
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

            view.epitaphText = Text(t, column.transform, "Epitaph", "", t.italicFont, 27f, t.muted, TextAlignmentOptions.Center);
            view.epitaphText.rectTransform.sizeDelta = new Vector2(1400f, 44f);
            Size(view.epitaphText.gameObject, 44f);

            Size(Rect("Gap", column.transform, Center, Center), 12f);

            var table = Panel(t, column.transform, "Table");
            table.rectTransform.sizeDelta = new Vector2(620f, 226f);
            Size(table.gameObject, 226f);
            view.levelValue = TableRow(t, table.transform, "end.level", 0);
            view.timeValue = TableRow(t, table.transform, "end.time", 1);
            view.killValue = TableRow(t, table.transform, "end.kills", 2);
            view.buildValue = TableRow(t, table.transform, "end.build", 3);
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
            view.retryItem = ActionButton(t, buttons.transform, "end.retry", true, 262f);
            view.mainMenuItem = ActionButton(t, buttons.transform, "end.mainmenu", false, 300f);
            view.menu = MakeList(buttons, true, new MenuItemView[] { view.retryItem, view.mainMenuItem });

            BuildVictory(t, overlay.transform, view);
            overlay.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Victory "Fajar Emas" (spec 2026-10-17 §5.1): gold vignette, turning rays, soft glow, gold motes, then
        /// crest, stamped title, banner, epitaph, 3-column plaque, build and buttons. Fixed positions (y from the screen
        /// centre) so the rays stay centred on the title.</summary>
        static void BuildVictory(UiTheme t, Transform parent, EndScreenView view)
        {
            const float titleY = 150f;
            var go = Rect("Victory", parent, Vector2.zero, Vector2.one);
            var reveal = go.AddComponent<VictoryReveal>();
            reveal.theme = t;
            view.victory = reveal;
            view.vignetteGold = Backdrop(go.transform, "VignetteGold", t.vignetteGold, Color.white);

            var rays = Img(go.transform, "Rays", t.rays, UiTheme.WithAlpha(t.goldHi, 0.75f));
            Place(rays.gameObject, Center, new Vector2(0f, titleY), new Vector2(1800f, 1800f), Center);
            reveal.rays = rays.rectTransform;
            var glow = Img(go.transform, "Glow", t.mote, new Color(1f, 214 / 255f, 120 / 255f, 0.38f * LinearGlow));
            Place(glow.gameObject, Center, new Vector2(0f, titleY), new Vector2(980f, 440f), Center);

            var motes = Rect("Motes", go.transform, Vector2.zero, Vector2.one).AddComponent<MoteField>();
            motes.area = (RectTransform)motes.transform;
            motes.mote = t.mote;
            motes.color = UiTheme.WithAlpha(t.goldHi, 0.85f);
            motes.count = 30;
            motes.sizeRange = new Vector2(6f, 12f);
            motes.xRange = new Vector2(0.05f, 0.95f);

            CanvasGroup Group(string name, float y, Vector2 size)
            {
                var g = Rect(name, go.transform, Center, Center);
                Place(g, Center, new Vector2(0f, y), size, Center);
                return g.AddComponent<CanvasGroup>();
            }

            reveal.crest = Group("Crest", 262f, new Vector2(560f, 119f));
            Stretch(Img(reveal.crest.transform, "Laurel", t.laurel, Color.white).rectTransform);

            var titleRoot = Rect("TitleRoot", go.transform, Center, Center);
            Place(titleRoot, Center, new Vector2(0f, titleY), new Vector2(1400f, 130f), Center);
            reveal.titleRoot = (RectTransform)titleRoot.transform;
            reveal.title = Text(t, titleRoot.transform, "Title", EndScreenView.VictoryTitle, t.titleHeavyFont, 84f, t.goldHi, TextAlignmentOptions.Center, 14f);
            reveal.title.textWrappingMode = TextWrappingModes.NoWrap;
            reveal.title.enableVertexGradient = true;
            reveal.title.colorGradient = new VertexGradient(t.goldHi, t.goldHi, t.goldDeep, t.goldDeep);
            reveal.title.color = Color.white;
            Stretch(reveal.title.rectTransform);

            reveal.banner = Group("BareHandBanner", 62f, new Vector2(660f, 48f));
            Stretch(Img(reveal.banner.transform, "Ribbon", t.ribbon, Color.white).rectTransform);
            var bannerText = Localize(Text(t, reveal.banner.transform, "Text", "", t.titleFont, 24f, UiTheme.Hex(0x10221A), TextAlignmentOptions.Center, 18f), "end.barehand", upper: true);
            Stretch(bannerText.rectTransform);
            view.bareHandBanner = reveal.banner.gameObject;

            reveal.epitaph = Group("Epitaph", 8f, new Vector2(1400f, 44f));
            view.victoryEpitaph = Text(t, reveal.epitaph.transform, "Text", "", t.italicFont, 30f, UiTheme.Hex(0xCDBF98), TextAlignmentOptions.Center);
            Stretch(view.victoryEpitaph.rectTransform);

            reveal.plaque = Group("Plaque", -84f, new Vector2(600f, 112f));
            var frame = Panel(t, reveal.plaque.transform, "Frame", studs: true);
            frame.color = new Color(1f, 0.93f, 0.8f);
            Stretch(frame.rectTransform);
            string[] keys = { "end.level", "end.time", "end.kills" };
            var values = new TextMeshProUGUI[3];
            for (int i = 0; i < 3; i++)
            {
                var cell = Rect("Cell" + i, reveal.plaque.transform, new Vector2(i / 3f, 0f), new Vector2((i + 1) / 3f, 1f));
                values[i] = Text(t, cell.transform, "Value", "", t.titleFont, 32f, t.goldHi, TextAlignmentOptions.Center);
                Place(values[i].gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(190f, 50f), new Vector2(0.5f, 1f));
                var label = TextKey(t, cell.transform, keys[i], t.bodyFont, 18f, UiTheme.Hex(0xA8956A), TextAlignmentOptions.Center, 22f);
                label.fontStyle = FontStyles.UpperCase;
                Place(label.gameObject, new Vector2(0.5f, 0f), new Vector2(0f, 12f), new Vector2(190f, 30f), new Vector2(0.5f, 0f));
                if (i > 0)
                {
                    var split = Img(cell.transform, "Split", t.white, UiTheme.WithAlpha(t.victory, 0.3f));
                    split.rectTransform.anchorMin = new Vector2(0f, 0.18f);
                    split.rectTransform.anchorMax = new Vector2(0f, 0.82f);
                    split.rectTransform.sizeDelta = new Vector2(1f, 0f);
                }
            }
            view.victoryLevel = values[0];
            reveal.timeValue = values[1];
            reveal.killValue = values[2];

            reveal.build = Group("Build", -168f, new Vector2(1200f, 40f));
            view.victoryBuild = Text(t, reveal.build.transform, "Text", "", t.bodyFont, 25f, UiTheme.Hex(0xD9C99C), TextAlignmentOptions.Center);
            view.victoryBuild.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(view.victoryBuild, 16f);
            Stretch(view.victoryBuild.rectTransform);

            reveal.buttons = Group("Buttons", -246f, new Vector2(620f, 64f));
            var hb = reveal.buttons.gameObject.AddComponent<HorizontalLayoutGroup>();
            hb.spacing = 20f;
            hb.childAlignment = TextAnchor.MiddleCenter;
            hb.childControlWidth = hb.childControlHeight = true;
            hb.childForceExpandWidth = hb.childForceExpandHeight = false;
            reveal.retryItem = ActionButton(t, reveal.buttons.transform, "end.retry", true, 262f);
            reveal.mainMenuItem = ActionButton(t, reveal.buttons.transform, "end.mainmenu", false, 300f);
            foreach (var edge in reveal.retryItem.GetComponentsInChildren<Image>(true))
                if (edge.name == "Edge") edge.color = t.victory;
            reveal.menu = MakeList(reveal.buttons.gameObject, true, new MenuItemView[] { reveal.retryItem, reveal.mainMenuItem });

            go.SetActive(false);
        }

        /// <summary>Label (muted caps) on the left, value on the right; returns the value text.</summary>
        static TextMeshProUGUI TableRow(UiTheme t, Transform table, string key, int row)
        {
            float y = -24f - row * 46f;
            var l = TextKey(t, table, key, t.bodyFont, 21f, t.muted, TextAlignmentOptions.MidlineLeft, 20f);
            string label = key;
            Place(l.gameObject, new Vector2(0f, 1f), new Vector2(40f, y), new Vector2(150f, 42f));
            var value = Text(t, table, label + " Value", "", t.bodyFont, 27f, t.text, TextAlignmentOptions.MidlineRight);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            Place(value.gameObject, new Vector2(1f, 1f), new Vector2(-40f, y), new Vector2(410f, 42f), new Vector2(1f, 1f));
            return value;
        }

        // ---------- Inventory ----------

        static readonly Vector2 TopLeft = new Vector2(0f, 1f), TopRight = new Vector2(1f, 1f);
        static readonly Vector2 InventoryCard = new Vector2(580f, 750f);

        /// <summary>Spec 2026-12-12: the held and the reserve weapon side by side, with stats and buffs.</summary>
        static InventoryView BuildInventory(UiTheme t, Transform parent)
        {
            var go = Rect("Inventory", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<InventoryView>();
            var overlay = Backdrop(go.transform, "Root", t.white, Dim72, raycast: true);
            view.root = overlay.gameObject;

            var panel = Panel(t, overlay.transform, "Panel");
            Place(panel.gameObject, Center, Vector2.zero, new Vector2(1264f, 916f), Center);
            Localize(Line(t, panel.transform, "Title", "", t.titleFont, 42f, t.brassHi, TopCenter, new Vector2(0f, -26f), new Vector2(900f, 56f), 30f), "inventory.title");

            view.heldCard = BuildInventoryCard(t, panel.transform, "Held", "inventory.held", -302f);
            view.reserveCard = BuildInventoryCard(t, panel.transform, "Reserve", "inventory.reserve", 302f);
            view.heldCard.holdText.gameObject.SetActive(false);

            view.hintText = Line(t, panel.transform, "Hint", IdText("inventory.hint"), t.bodyFont, 21f, t.muted, BottomCenter, new Vector2(0f, 22f), new Vector2(900f, 32f), 20f);
            view.hintText.fontStyle = FontStyles.UpperCase;

            overlay.gameObject.SetActive(false);
            return view;
        }

        static InventoryCardView BuildInventoryCard(UiTheme t, Transform parent, string name, string captionKey, float x)
        {
            const float pad = 32f, nameX = pad + 140f;
            float w = InventoryCard.x - 2f * pad;
            var go = Rect(name, parent, Vector2.zero, Vector2.one);
            Place(go, TopCenter, new Vector2(x, -94f), InventoryCard, TopCenter);
            var card = go.AddComponent<InventoryCardView>();
            card.theme = t;
            card.glow = Img(go.transform, "Glow", t.mote, UiTheme.WithAlpha(t.potion, 0.22f * LinearGlow));
            card.glow.type = Image.Type.Sliced;
            card.glow.pixelsPerUnitMultiplier = 0.3f;
            Inset(card.glow.rectTransform, -24f, -24f, -24f, -24f);
            card.glow.enabled = false;
            card.frame = Img(go.transform, "Frame", t.panel, Color.white, raycast: true);
            card.frame.type = Image.Type.Sliced;
            Stretch(card.frame.rectTransform);
            Localize(Line(t, go.transform, "Caption", "", t.titleFont, 20f, t.potion, TopCenter, new Vector2(0f, -16f), new Vector2(w, 30f), 20f), captionKey);

            card.empty = Rect("Empty", go.transform, Vector2.zero, Vector2.one);
            Localize(Line(t, card.empty.transform, "Title", "", t.titleFont, 30f, t.muted, Center, new Vector2(0f, 30f), new Vector2(w, 44f), 4f), "inventory.empty");
            Localize(Line(t, card.empty.transform, "Text", "", t.italicFont, 24f, t.muted, Center, new Vector2(0f, -34f), new Vector2(400f, 70f)), "inventory.empty.hint");
            card.empty.SetActive(false);

            card.content = Rect("Content", go.transform, Vector2.zero, Vector2.one);
            var c = card.content.transform;
            card.icon = Img(c, "Icon", null, Color.white);
            card.icon.preserveAspect = true;
            Place(card.icon.gameObject, TopLeft, new Vector2(pad, -52f), new Vector2(120f, 120f), TopLeft);
            card.nameText = Line(t, c, "Name", "Nama", t.titleFont, 34f, CardName, TopLeft, new Vector2(nameX, -72f), new Vector2(w - 140f, 50f), 4f, TextAlignmentOptions.MidlineLeft);
            card.nameText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.nameText, 20f);
            card.holdText = Localize(Line(t, c, "Hold", "", t.bodyFont, 21f, t.potion, TopLeft, new Vector2(nameX, -122f), new Vector2(w - 140f, 32f), 10f, TextAlignmentOptions.MidlineLeft), "inventory.hold");
            card.techniqueText = Line(t, c, "Technique", "", t.italicFont, 22f, t.brassHi, TopLeft, new Vector2(nameX, -150f), new Vector2(w - 140f, 32f), 0f, TextAlignmentOptions.MidlineLeft);
            card.techniqueText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(card.techniqueText, 15f);

            Place(Divider(t, c, w).gameObject, TopCenter, new Vector2(0f, -188f), new Vector2(w, 14f), Center);
            // Same font and size on both sides, so the two multi-line texts stay row by row. Eleven rows at most (staff).
            card.statLabels = Line(t, c, "StatLabels", "", t.bodyFont, 22f, t.muted, TopLeft, new Vector2(pad, -202f), new Vector2(w * 0.6f, 296f), 0f, TextAlignmentOptions.TopLeft);
            card.statValues = Line(t, c, "StatValues", "", t.bodyFont, 22f, t.text, TopRight, new Vector2(-pad, -202f), new Vector2(w * 0.4f, 296f), 0f, TextAlignmentOptions.TopRight);

            Place(Divider(t, c, w).gameObject, TopCenter, new Vector2(0f, -508f), new Vector2(w, 14f), Center);
            Localize(Line(t, c, "BuffHeading", "", t.titleFont, 20f, t.brassHi, TopLeft, new Vector2(pad, -520f), new Vector2(w, 30f), 20f, TextAlignmentOptions.MidlineLeft), "inventory.buffs");
            card.noBuffsText = Localize(Line(t, c, "NoBuffs", "", t.italicFont, 23f, t.muted, TopLeft, new Vector2(pad, -554f), new Vector2(w, 34f), 0f, TextAlignmentOptions.MidlineLeft), "inventory.nobuffs");

            card.buffRows = new InventoryCardView.BuffRow[3]; // every weapon has three buffs
            for (int i = 0; i < card.buffRows.Length; i++)
            {
                var row = Rect("Buff" + (i + 1), c, Vector2.zero, Vector2.one);
                Place(row, TopLeft, new Vector2(pad, -554f - i * 60f), new Vector2(w, 56f), TopLeft);
                var icon = Img(row.transform, "Icon", null, Color.white);
                icon.preserveAspect = true;
                Place(icon.gameObject, TopLeft, new Vector2(0f, -2f), new Vector2(52f, 52f), TopLeft);
                var title = Line(t, row.transform, "Title", "", t.titleFont, 20f, CardName, TopLeft, new Vector2(66f, 0f), new Vector2(w - 66f, 28f), 0f, TextAlignmentOptions.MidlineLeft);
                var effect = Line(t, row.transform, "Effect", "", t.bodyFont, 21f, t.text, TopLeft, new Vector2(66f, -27f), new Vector2(w - 66f, 29f), 0f, TextAlignmentOptions.MidlineLeft);
                effect.textWrappingMode = TextWrappingModes.NoWrap;
                AutoSize(effect, 14f);
                card.buffRows[i] = new InventoryCardView.BuffRow { root = row, icon = icon, title = title, effect = effect };
            }
            return card;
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
            Localize(Line(t, panel.transform, "Title", "", t.titleFont, 46f, t.brassHi, TopCenter, new Vector2(0f, -33f), new Vector2(700f, 60f), 36f), "pause.title");
            var rule = Divider(t, panel.transform, 590f);
            Place(rule.gameObject, TopCenter, new Vector2(0f, -118f), new Vector2(590f, 14f), Center);

            var menu = Rect("Menu", panel.transform, Vector2.zero, Vector2.one);
            Place(menu, TopCenter, new Vector2(0f, -149f), new Vector2(700f, 6 * 52f), TopCenter);
            Column(menu, 0f);
            view.resumeItem = MenuButton(t, menu.transform, "pause.resume", MenuStyle.Center, 29f, 52f);
            view.howToItem = MenuButton(t, menu.transform, "menu.howto", MenuStyle.Center, 29f, 52f);
            view.settingsItem = MenuButton(t, menu.transform, "menu.settings", MenuStyle.Center, 29f, 52f);
            view.restartItem = MenuButton(t, menu.transform, "pause.restart", MenuStyle.Center, 29f, 52f);
            view.mainMenuItem = MenuButton(t, menu.transform, "pause.mainmenu", MenuStyle.Center, 29f, 52f);
            view.quitItem = MenuButton(t, menu.transform, "menu.quit", MenuStyle.Center, 29f, 52f);
            view.homeMenu = MakeList(home, false, new MenuItemView[]
                { view.resumeItem, view.howToItem, view.settingsItem, view.restartItem, view.mainMenuItem, view.quitItem });

            view.statusText = Line(t, panel.transform, "Status", "", t.italicFont, 23f, t.muted, BottomCenter, new Vector2(0f, 30f), new Vector2(765f, 36f));
            view.statusText.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(view.statusText, 14f);

            var hint = Line(t, overlay.transform, "Hint", IdText("pause.hint"), t.bodyFont, 21f, t.muted, new Vector2(1f, 0f), new Vector2(-84f, 52f), new Vector2(400f, 30f), 20f, TextAlignmentOptions.BottomRight);
            Localize(hint, "pause.hint");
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
