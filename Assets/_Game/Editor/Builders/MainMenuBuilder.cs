using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Razef.Editor.UIKit;

namespace Razef.Editor
{
    /// <summary>
    /// Builds <c>MainMenuUI.prefab</c> (spec §5.1). Positions are the approved mockup's, measured at its 912 px
    /// preview width and scaled ×2.105 to the 1920×1080 reference canvas.
    /// </summary>
    public static class MainMenuBuilder
    {
        const float Left = 134f; // 7% of 1920

        public static void BuildPrefab()
        {
            var t = UiTheme.Load();
            if (t == null) { UIArtBuilder.BuildAll(); t = UiTheme.Load(); }
            if (AssetDatabase.LoadAssetAtPath<GameObject>(UIPagesBuilder.SettingsPath) == null) UIPagesBuilder.BuildAll();
            BuilderUtil.EnsureFolder("Assets/_Game/Prefabs/UI");
            BuilderUtil.InScratchScene(() =>
            {
                var root = Build(t);
                PrefabUtility.SaveAsPrefabAsset(root, SceneBuilder.MainMenuUIPath);
                Object.DestroyImmediate(root);
            });
        }

        static GameObject Build(UiTheme t)
        {
            var root = new GameObject("MainMenuUI", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root.AddComponent<GraphicRaycaster>();
            var ui = root.AddComponent<MainMenuUI>();
            ui.theme = t;

            // Layers: background → silhouette → fog → motes → UI (spec §5.1).
            Backdrop(root.transform, "Background", t.background, Color.white);
            BuildSilhouette(t, root.transform);
            var fog = Img(root.transform, "Fog", t.fog, Color.white);
            fog.rectTransform.anchorMin = Vector2.zero;
            fog.rectTransform.anchorMax = new Vector2(1f, 0.38f);
            fog.rectTransform.offsetMin = fog.rectTransform.offsetMax = Vector2.zero;
            var motes = Rect("Motes", root.transform, Vector2.zero, Vector2.one).AddComponent<MoteField>();
            motes.area = (RectTransform)motes.transform;
            motes.mote = t.mote;
            motes.color = UiTheme.WithAlpha(t.potion, 0.7f);
            motes.count = 8;

            var home = BuildHome(t, root.transform, ui);
            var howTo = SubPage(t, root.transform, "Page HowToPlay", UIPagesBuilder.HowToPlayPath, out ui.howTo);
            var settings = SubPage(t, root.transform, "Page Settings", UIPagesBuilder.SettingsPath, out ui.settings);
            var credits = SubPage(t, root.transform, "Page Credits", UIPagesBuilder.CreditsPath, out ui.credits);

            ui.pages = root.AddComponent<PageHost>();
            ui.pages.pages = new[] { home, howTo, settings, credits };

            var fadeImg = Backdrop(root.transform, "Fade", t.white, t.ink, raycast: true);
            ui.fade = fadeImg.gameObject.AddComponent<CanvasGroup>();
            ui.fade.alpha = 0f;
            ui.fade.blocksRaycasts = false;
            ui.fade.interactable = false;
            return root;
        }

        /// <summary>Right-anchored, 96% of the screen height, its foot cut by the bottom edge (the PNG has a 30-unit
        /// transparent margin round the figure, hence the offsets beyond the mockup's 6% / −2%).</summary>
        static void BuildSilhouette(UiTheme t, Transform parent)
        {
            var img = Img(parent, "Alchemist", t.alchemist, Color.white);
            img.preserveAspect = true;
            var rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            float h = 0.96f * 1080f;
            rt.sizeDelta = new Vector2(h * t.alchemist.rect.width / t.alchemist.rect.height, h);
            rt.anchoredPosition = new Vector2(-120f, -67f);
        }

        static CanvasGroup BuildHome(UiTheme t, Transform parent, MainMenuUI ui)
        {
            var home = Rect("Home", parent, Vector2.zero, Vector2.one);
            var group = home.AddComponent<CanvasGroup>();

            var title = Text(t, home.transform, "Title", "RAZEF'S\nREVENGE", t.titleFont, 72f, t.brassHi, TextAlignmentOptions.TopLeft, 12f);
            title.lineSpacing = -28f;
            title.textWrappingMode = TextWrappingModes.NoWrap;
            Place(title.gameObject, new Vector2(0f, 1f), new Vector2(Left, -114f), new Vector2(900f, 170f));

            // "◆ JOURNEY ◆": the diamonds are sprites (the fonts have no ◆ glyph, and no em-dash is used in-game).
            var subRow = Rect("Subtitle", home.transform, Vector2.zero, Vector2.one);
            Place(subRow, new Vector2(0f, 1f), new Vector2(Left, -290f), new Vector2(800f, 40f));
            var h = subRow.AddComponent<HorizontalLayoutGroup>();
            h.spacing = 18f;
            h.childAlignment = TextAnchor.MiddleLeft;
            h.childControlWidth = h.childControlHeight = true;
            h.childForceExpandWidth = h.childForceExpandHeight = false;
            var leftGem = Diamond(t, subRow.transform, 12f, t.potion);
            Size(leftGem.gameObject, 12f, 12f);
            var sub = TextKey(t, subRow.transform, "menu.subtitle", t.bodyFont, 25f, t.potion, TextAlignmentOptions.MidlineLeft, 58f);
            sub.textWrappingMode = TextWrappingModes.NoWrap;
            var rightGem = Diamond(t, subRow.transform, 12f, t.potion);
            Size(rightGem.gameObject, 12f, 12f);

            var rule = Divider(t, home.transform, 537f);
            Place(rule.gameObject, new Vector2(0f, 1f), new Vector2(Left + 268f, -358f), new Vector2(537f, 14f), new Vector2(0.5f, 0.5f));

            var column = Rect("Menu", home.transform, Vector2.zero, Vector2.one);
            Place(column, new Vector2(0f, 1f), new Vector2(Left, -398f), new Vector2(640f, 5 * 64f));
            Column(column, 0f, TextAnchor.UpperLeft);
            ui.startItem = MenuButton(t, column.transform, "menu.start", MenuStyle.Left, 36f, 64f);
            ui.howToItem = MenuButton(t, column.transform, "menu.howto", MenuStyle.Left, 36f, 64f);
            ui.settingsItem = MenuButton(t, column.transform, "menu.settings", MenuStyle.Left, 36f, 64f);
            ui.creditsItem = MenuButton(t, column.transform, "menu.credits", MenuStyle.Left, 36f, 64f);
            ui.quitItem = MenuButton(t, column.transform, "menu.quit", MenuStyle.Left, 36f, 64f);
            foreach (var item in new[] { ui.startItem, ui.howToItem, ui.settingsItem, ui.creditsItem, ui.quitItem })
                item.accent.rectTransform.sizeDelta = new Vector2(4f, 0f);
            ui.homeMenu = MakeList(home, false, new MenuItemView[] { ui.startItem, ui.howToItem, ui.settingsItem, ui.creditsItem, ui.quitItem });

            var footer = Text(t, home.transform, "Footer", "v" + Application.version, t.italicFont, 23f, t.muted, TextAlignmentOptions.BottomLeft, 9f);
            ui.footer = footer;
            Place(footer.gameObject, Vector2.zero, new Vector2(Left, 60f), new Vector2(800f, 34f), Vector2.zero);
            return group;
        }

        /// <summary>A sub-page wrapper: ink@0.6 dim over the menu, then the shared page prefab (nested).</summary>
        static CanvasGroup SubPage<T>(UiTheme t, Transform parent, string name, string prefabPath, out T view) where T : MenuPageView
        {
            var wrap = Rect(name, parent, Vector2.zero, Vector2.one);
            var group = wrap.AddComponent<CanvasGroup>();
            Backdrop(wrap.transform, "Dim", t.white, UiTheme.WithAlpha(t.ink, CssDim(0.6f)), raycast: true);
            var page = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath), wrap.transform);
            Stretch((RectTransform)page.transform);
            view = page.GetComponent<T>();
            group.alpha = 0f;
            wrap.SetActive(false);
            return group;
        }
    }
}
