using Razef.Core;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.Editor
{
    /// <summary>Builds the GameUI prefab (HUD, choice panel, end screen, pause menu, prompt) with uGUI + TextMeshPro.</summary>
    public static class UIBuilder
    {
        public const string PrefabPath = "Assets/_Game/Prefabs/UI/GameUI.prefab";

        static readonly Color PanelColor = new Color(0.16f, 0.12f, 0.09f, 0.97f);
        static readonly Color CardColor = new Color(0.27f, 0.21f, 0.15f, 1f);
        static readonly Color Dim = new Color(0f, 0f, 0f, 0.7f);
        static readonly Color Gold = new Color(1f, 0.82f, 0.35f);
        static readonly Color TextColor = new Color(0.95f, 0.92f, 0.85f);

        [MenuItem("Razef/Build/UI")]
        static void BuildMenu() => BuildGameUI(true);

        public static void BuildGameUI(bool overwrite)
        {
            if (!overwrite && AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null) { Assign(); return; }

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

            ui.hud = BuildHud(root.transform);
            ui.interactPrompt = BuildPrompt(root.transform);
            ui.choicePanel = BuildChoicePanel(root.transform);
            ui.endScreen = BuildEndScreen(root.transform);
            ui.pauseMenu = BuildPauseMenu(root.transform);

            BuilderUtil.EnsureFolder("Assets/_Game/Prefabs/UI");
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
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

        // ---------- views ----------

        static HUDView BuildHud(Transform parent)
        {
            var hudGo = Rect("HUD", parent, Vector2.zero, Vector2.one);
            var hud = hudGo.AddComponent<HUDView>();

            var hpBack = Box("HPBar", hudGo.transform, new Color(0.15f, 0.05f, 0.05f, 0.9f));
            Place(hpBack, new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(420f, 32f));
            hud.hpFill = Fill(hpBack.transform, new Color(0.85f, 0.15f, 0.15f));
            hud.hpText = Text("HPText", hpBack.transform, "100/100", 22, TextAlignmentOptions.Center);
            Stretch(hud.hpText.rectTransform);

            var dodgeBack = Box("DodgeBar", hudGo.transform, new Color(0.08f, 0.1f, 0.15f, 0.9f));
            Place(dodgeBack, new Vector2(0f, 1f), new Vector2(30f, -68f), new Vector2(200f, 10f));
            hud.dodgeFill = Fill(dodgeBack.transform, new Color(0.35f, 0.65f, 1f));

            var swatch = Box("WeaponSwatch", hudGo.transform, Color.white);
            Place(swatch, new Vector2(0f, 1f), new Vector2(30f, -90f), new Vector2(30f, 30f));
            hud.weaponSwatch = swatch.GetComponent<Image>();
            hud.weaponText = Text("WeaponText", hudGo.transform, "Tinju", 26, TextAlignmentOptions.MidlineLeft);
            Place(hud.weaponText.gameObject, new Vector2(0f, 1f), new Vector2(70f, -88f), new Vector2(400f, 34f));
            hud.buffsText = Text("BuffsText", hudGo.transform, "", 20, TextAlignmentOptions.TopLeft);
            Place(hud.buffsText.gameObject, new Vector2(0f, 1f), new Vector2(30f, -130f), new Vector2(420f, 260f));

            hud.levelText = Text("LevelText", hudGo.transform, "Safe Room", 30, TextAlignmentOptions.TopRight);
            Place(hud.levelText.gameObject, new Vector2(1f, 1f), new Vector2(-30f, -30f), new Vector2(400f, 40f), pivot: new Vector2(1f, 1f));
            hud.enemiesText = Text("EnemiesText", hudGo.transform, "Musuh: 0", 24, TextAlignmentOptions.TopRight);
            Place(hud.enemiesText.gameObject, new Vector2(1f, 1f), new Vector2(-30f, -72f), new Vector2(400f, 34f), pivot: new Vector2(1f, 1f));
            return hud;
        }

        static InteractPromptView BuildPrompt(Transform parent)
        {
            var go = Rect("InteractPrompt", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<InteractPromptView>();
            var box = Box("Root", go.transform, new Color(0f, 0f, 0f, 0.6f));
            Place(box, new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(420f, 56f), pivot: new Vector2(0.5f, 0f));
            view.root = box;
            view.label = Text("Label", box.transform, "[E] Altar Grimoire", 28, TextAlignmentOptions.Center);
            view.label.color = Gold;
            Stretch(view.label.rectTransform);
            box.SetActive(false);
            return view;
        }

        static ChoicePanelView BuildChoicePanel(Transform parent)
        {
            var go = Rect("ChoicePanel", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<ChoicePanelView>();
            var overlay = Box("Root", go.transform, Dim);
            Stretch(overlay.GetComponent<RectTransform>());
            view.root = overlay;

            var panel = Box("Panel", overlay.transform, PanelColor);
            Place(panel, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1640f, 860f), pivot: new Vector2(0.5f, 0.5f));

            view.titleText = Text("Title", panel.transform, "MathGate — Altar Grimoire", 46, TextAlignmentOptions.Center);
            view.titleText.color = Gold;
            Place(view.titleText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(1500f, 60f), pivot: new Vector2(0.5f, 1f));
            view.threatText = Text("Threat", panel.transform, "Threat Level: 0 Melee, 0 Ranged", 28, TextAlignmentOptions.Center);
            Place(view.threatText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(1500f, 40f), pivot: new Vector2(0.5f, 1f));

            var row = Rect("Cards", panel.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            var rowRect = row.GetComponent<RectTransform>();
            rowRect.sizeDelta = new Vector2(1540f, 560f);
            rowRect.anchoredPosition = new Vector2(0f, -10f);
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.spacing = 24f;
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;

            view.cards = new ChoiceCardView[4];
            for (int i = 0; i < 4; i++) view.cards[i] = BuildCard(row.transform, i);

            var keep = Button("KeepUnarmed", panel.transform, "Tetap Tangan Kosong", new Color(0.35f, 0.3f, 0.25f));
            Place(keep.gameObject, new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(460f, 64f), pivot: new Vector2(0.5f, 0f));
            view.keepUnarmedButton = keep;

            overlay.SetActive(false);
            return view;
        }

        static ChoiceCardView BuildCard(Transform parent, int index)
        {
            var card = Box($"Card_{index}", parent, CardColor);
            card.GetComponent<RectTransform>().sizeDelta = new Vector2(360f, 540f);
            var view = card.AddComponent<ChoiceCardView>();
            view.button = card.AddComponent<Button>();
            view.button.targetGraphic = card.GetComponent<Image>();
            var colors = view.button.colors;
            colors.highlightedColor = new Color(1.25f, 1.2f, 1.1f);
            view.button.colors = colors;

            var accent = Box("Accent", card.transform, Color.white);
            Place(accent, new Vector2(0f, 1f), Vector2.zero, new Vector2(360f, 10f));
            view.accent = accent.GetComponent<Image>();

            view.keyText = Text("Key", card.transform, "[1]", 26, TextAlignmentOptions.TopLeft);
            view.keyText.color = Gold;
            Place(view.keyText.gameObject, new Vector2(0f, 1f), new Vector2(18f, -22f), new Vector2(80f, 34f));
            view.kindText = Text("Kind", card.transform, "Buff", 22, TextAlignmentOptions.TopRight);
            Place(view.kindText.gameObject, new Vector2(1f, 1f), new Vector2(-18f, -24f), new Vector2(200f, 30f), pivot: new Vector2(1f, 1f));
            view.nameText = Text("Name", card.transform, "Nama", 34, TextAlignmentOptions.Top);
            Place(view.nameText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(330f, 90f), pivot: new Vector2(0.5f, 1f));
            view.benefitText = Text("Benefit", card.transform, "", 24, TextAlignmentOptions.Top);
            Place(view.benefitText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(330f, 70f), pivot: new Vector2(0.5f, 1f));
            view.tradeoffText = Text("Tradeoff", card.transform, "", 24, TextAlignmentOptions.Top);
            Place(view.tradeoffText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -232f), new Vector2(330f, 70f), pivot: new Vector2(0.5f, 1f));
            view.statsText = Text("Stats", card.transform, "", 22, TextAlignmentOptions.TopLeft);
            Place(view.statsText.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, -310f), new Vector2(320f, 220f), pivot: new Vector2(0.5f, 1f));
            return view;
        }

        static EndScreenView BuildEndScreen(Transform parent)
        {
            var go = Rect("EndScreen", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<EndScreenView>();
            var overlay = Box("Root", go.transform, new Color(0f, 0f, 0f, 0.85f));
            Stretch(overlay.GetComponent<RectTransform>());
            view.root = overlay;

            view.titleText = Text("Title", overlay.transform, "VICTORY", 96, TextAlignmentOptions.Center);
            Place(view.titleText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 230f), new Vector2(1200f, 130f), pivot: new Vector2(0.5f, 0.5f));
            var banner = Text("BareHandBanner", overlay.transform, "Razef Bare-Hand Run!", 44, TextAlignmentOptions.Center);
            banner.color = Gold;
            Place(banner.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(1200f, 60f), pivot: new Vector2(0.5f, 0.5f));
            view.bareHandBanner = banner.gameObject;
            view.statsText = Text("Stats", overlay.transform, "", 32, TextAlignmentOptions.Center);
            Place(view.statsText.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(1200f, 200f), pivot: new Vector2(0.5f, 0.5f));
            view.restartButton = Button("Restart", overlay.transform, "Main Lagi", new Color(0.55f, 0.35f, 0.15f));
            Place(view.restartButton.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -200f), new Vector2(380f, 72f), pivot: new Vector2(0.5f, 0.5f));

            overlay.SetActive(false);
            return view;
        }

        static PauseMenuView BuildPauseMenu(Transform parent)
        {
            var go = Rect("PauseMenu", parent, Vector2.zero, Vector2.one);
            var view = go.AddComponent<PauseMenuView>();
            var overlay = Box("Root", go.transform, Dim);
            Stretch(overlay.GetComponent<RectTransform>());
            view.root = overlay;

            var title = Text("Title", overlay.transform, "PAUSE", 72, TextAlignmentOptions.Center);
            Place(title.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 200f), new Vector2(800f, 100f), pivot: new Vector2(0.5f, 0.5f));
            view.resumeButton = Button("Resume", overlay.transform, "Lanjut", new Color(0.3f, 0.45f, 0.3f));
            Place(view.resumeButton.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(360f, 70f), pivot: new Vector2(0.5f, 0.5f));
            view.restartButton = Button("Restart", overlay.transform, "Ulang", new Color(0.55f, 0.35f, 0.15f));
            Place(view.restartButton.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -30f), new Vector2(360f, 70f), pivot: new Vector2(0.5f, 0.5f));
            view.quitButton = Button("Quit", overlay.transform, "Keluar", new Color(0.45f, 0.18f, 0.18f));
            Place(view.quitButton.gameObject, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), new Vector2(360f, 70f), pivot: new Vector2(0.5f, 0.5f));

            overlay.SetActive(false);
            return view;
        }

        // ---------- helpers ----------

        static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        static GameObject Box(string name, Transform parent, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = color;
            return go;
        }

        static RectTransform Fill(Transform parent, Color color)
        {
            var fill = Box("Fill", parent, color).GetComponent<RectTransform>();
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            return fill;
        }

        static TextMeshProUGUI Text(string name, Transform parent, string text, float size, TextAlignmentOptions align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = TextColor;
            tmp.richText = true;
            tmp.raycastTarget = false;
            return tmp;
        }

        static Button Button(string name, Transform parent, string label, Color color)
        {
            var go = Box(name, parent, color);
            var button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            var text = Text("Label", go.transform, label, 30, TextAlignmentOptions.Center);
            Stretch(text.rectTransform);
            return button;
        }

        static void Place(GameObject go, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0f, 1f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }
    }
}
