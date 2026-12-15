using System.Collections.Generic;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Razef.Editor.UIKit;

namespace Razef.Editor
{
    /// <summary>
    /// Builds the pages shared by the main menu and the pause menu (spec §5.5): Cara Main, Pengaturan, Kredit.
    /// Each prefab is a full-screen page (CanvasGroup) holding a centered brass panel.
    /// </summary>
    public static class UIPagesBuilder
    {
        public const string Dir = "Assets/_Game/Prefabs/UI/Pages";
        public const string HowToPlayPath = Dir + "/HowToPlay.prefab";
        public const string SettingsPath = Dir + "/Settings.prefab";
        public const string CreditsPath = Dir + "/Credits.prefab";

        static readonly Vector2 Top = new Vector2(0.5f, 1f);
        static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

        [MenuItem("Razef/Build/UI Pages")]
        static void BuildMenu() => BuildAll();

        public static void BuildAll()
        {
            var t = UiTheme.Load();
            if (t == null) { UIArtBuilder.BuildAll(); t = UiTheme.Load(); }
            BuilderUtil.EnsureFolder(Dir);
            BuilderUtil.InScratchScene(() =>
            {
                Save(BuildHowToPlay(t), HowToPlayPath);
                Save(BuildSettings(t), SettingsPath);
                Save(BuildCredits(t), CreditsPath);
            });
        }

        static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        // ---------- shell ----------

        static (GameObject root, Transform panel) Shell<T>(UiTheme t, string name, Vector2 size, string titleKey, out T view)
            where T : MenuPageView
        {
            var root = new GameObject(name, typeof(RectTransform));
            Stretch((RectTransform)root.transform);
            root.AddComponent<CanvasGroup>();
            view = root.AddComponent<T>();

            var panel = Panel(t, root.transform, "Panel");
            Place(panel.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, size, new Vector2(0.5f, 0.5f));

            var heading = Localize(Text(t, panel.transform, "Title", "", t.titleFont, 44f, t.brassHi, TextAlignmentOptions.Center, 30f), titleKey);
            Place(heading.gameObject, Top, new Vector2(0f, -40f), new Vector2(size.x - 80f, 64f), Top);
            return (root, panel.transform);
        }

        static void Rule(UiTheme t, Transform panel, float y, float width)
        {
            var d = Divider(t, panel, width);
            Place(d.gameObject, Top, new Vector2(0f, y), new Vector2(width, 14f), new Vector2(0.5f, 0.5f));
        }

        static MenuButtonItem BackButton(UiTheme t, Transform panel)
        {
            var back = MenuButton(t, panel, "settings.back", MenuStyle.Center);
            Place(back.gameObject, Bottom, new Vector2(0f, 30f), new Vector2(360f, RowHeight), Bottom);
            return back;
        }

        static TextMeshProUGUI Label(UiTheme t, Transform parent, string text, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, float spacing = 0f)
        {
            var tmp = Text(t, parent, text, text, font, size, color, align, spacing);
            Place(tmp.gameObject, new Vector2(0f, 1f), pos, boxSize);
            return tmp;
        }

        static TextMeshProUGUI LabelKey(UiTheme t, Transform parent, string key, TMP_FontAsset font, float size, Color color,
            TextAlignmentOptions align, Vector2 pos, Vector2 boxSize, float spacing = 0f)
        {
            var tmp = Localize(Label(t, parent, key, font, size, color, align, pos, boxSize, spacing), key);
            tmp.name = key;
            return tmp;
        }

        static TextMeshProUGUI SectionHeading(UiTheme t, Transform parent, string key, Vector2 pos, float width)
        {
            var tmp = LabelKey(t, parent, key, t.bodyFont, 22f, t.muted, TextAlignmentOptions.MidlineLeft, pos, new Vector2(width, 32f), 22f);
            tmp.fontStyle = FontStyles.UpperCase;
            return tmp;
        }

        // ---------- Cara Main ----------

        /// <summary>Input (shown as-is, or a key when it is a word like "Klik kiri") and the localized action.</summary>
        static readonly (string input, string inputKey, string actionKey)[] Controls =
        {
            ("WASD", null, "howto.key.move"),
            ("Mouse", null, "howto.key.aim"),
            (null, "howto.input.click", "howto.key.attack"),
            (null, "howto.input.rightclick", "howto.key.aimzoom"),
            ("Shift", null, "howto.key.dodge"),
            ("Space", null, "howto.key.jump"),
            ("Q", null, "howto.key.swap"),
            ("Tab", null, "howto.key.inventory"),
            ("E", null, "howto.key.altar"),
            ("1\u20134", null, "howto.key.pick"),
            ("Esc", null, "howto.key.pause"),
            ("F1", null, "howto.key.debug"),
        };

        /// <summary>Weapons in the order of the technique column (name and technique keys exist for each).</summary>
        static readonly string[] TechniqueWeapons = { "sword", "spear", "hammer", "bow", "staff", "fists" };

        const int FlowLines = 4, LegendLines = 5;
        const float RowPitch = 40f;

        static readonly string[] Numerals = { "I", "II", "III", "IV" };

        /// <summary>Three columns: controls, weapon techniques, then the flow above the F1 legend. KEMBALI sits at the
        /// bottom; MULAI beside it is hidden until the main menu's Mulai opens the page (HowToPlayView.SetStartMode).</summary>
        static GameObject BuildHowToPlay(UiTheme t)
        {
            var size = new Vector2(1720f, 830f);
            var (root, panel) = Shell<HowToPlayView>(t, "HowToPlay", size, "howto.title", out var view);
            Rule(t, panel, -124f, 560f);

            const float top = -160f, controlsX = 70f, controlsW = 490f, techX = 610f, techW = 470f, rightX = 1130f, rightW = 540f;
            SectionHeading(t, panel, "howto.controls", new Vector2(controlsX, top), controlsW);
            for (int i = 0; i < Controls.Length; i++)
            {
                float y = top - 50f - i * RowPitch;
                var (input, inputKey, actionKey) = Controls[i];
                if (inputKey != null) LabelKey(t, panel, inputKey, t.titleFont, 22f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(controlsX, y), new Vector2(150f, 44f));
                else Label(t, panel, input, t.titleFont, 22f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(controlsX, y), new Vector2(150f, 44f));
                LabelKey(t, panel, actionKey, t.bodyFont, 26f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(controlsX + 160f, y), new Vector2(controlsW - 160f, 44f));
            }

            foreach (float x in new[] { techX - 25f, rightX - 25f })
            {
                var split = Img(panel, "Split", t.white, UiTheme.WithAlpha(t.brass, 0.25f));
                Place(split.gameObject, new Vector2(0f, 1f), new Vector2(x, top - 4f), new Vector2(1f, 530f), Top);
            }

            SectionHeading(t, panel, "howto.techniques", new Vector2(techX, top), techW);
            for (int i = 0; i < TechniqueWeapons.Length; i++)
            {
                float y = top - 48f - i * 80f;
                string id = TechniqueWeapons[i];
                LabelKey(t, panel, $"weapon.{id}.name", t.titleFont, 22f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(techX, y), new Vector2(techW, 36f));
                LabelKey(t, panel, $"weapon.{id}.technique", t.bodyFont, 24f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(techX, y - 34f), new Vector2(techW, 38f));
            }

            SectionHeading(t, panel, "howto.flow", new Vector2(rightX, top), rightW);
            for (int i = 0; i < FlowLines; i++)
            {
                float y = top - 48f - i * 44f;
                Label(t, panel, Numerals[i], t.titleFont, 22f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(rightX, y), new Vector2(56f, 40f));
                LabelKey(t, panel, $"howto.flow.{i}", t.bodyFont, 25f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(rightX + 60f, y), new Vector2(rightW - 60f, 40f));
            }

            float legendTop = top - 48f - FlowLines * 44f - 30f;
            SectionHeading(t, panel, "howto.legend", new Vector2(rightX, legendTop), rightW);
            var legend = new (Color color, bool dot)[]
            {
                (UiTheme.Hex(0xF2D04A), false), (UiTheme.Hex(0xE0483C), false), (UiTheme.Hex(0x4FD3E0), false), (t.text, false), (UiTheme.Hex(0x5BD47A), true),
            };
            for (int i = 0; i < LegendLines; i++)
            {
                float y = legendTop - 46f - i * 40f;
                var (color, dot) = legend[i];
                var swatch = dot ? Diamond(t, panel, 14f, color) : Img(panel, "Swatch", t.white, color);
                Place(swatch.gameObject, new Vector2(0f, 1f), new Vector2(rightX + 4f, y - 13f), dot ? new Vector2(14f, 14f) : new Vector2(30f, 5f), new Vector2(0f, 0.5f));
                if (dot)
                {
                    var red = Diamond(t, panel, 14f, UiTheme.Hex(0xE0483C));
                    Place(red.gameObject, new Vector2(0f, 1f), new Vector2(rightX + 22f, y - 13f), new Vector2(14f, 14f), new Vector2(0f, 0.5f));
                }
                LabelKey(t, panel, $"howto.legend.{i}", t.bodyFont, 24f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(rightX + 60f, y), new Vector2(rightW - 60f, 36f));
            }

            view.back = BackButton(t, panel);
            view.start = MenuButton(t, panel, "menu.start", MenuStyle.Center);
            Place(view.start.gameObject, Bottom, new Vector2(HowToPlayView.StartModeOffset, 30f), new Vector2(360f, RowHeight), Bottom);
            view.start.gameObject.SetActive(false);
            view.menu = MakeList(root, true, new MenuItemView[] { view.back, view.start });
            return root;
        }

        // ---------- Pengaturan ----------

        static GameObject BuildSettings(UiTheme t)
        {
            var size = new Vector2(1060f, 910f);
            var (root, panel) = Shell<SettingsView>(t, "Settings", size, "settings.title", out var view);
            Rule(t, panel, -124f, 520f);

            var column = Rect("Rows", panel, Vector2.zero, Vector2.one);
            Place(column, Top, new Vector2(0f, -156f), new Vector2(size.x - 140f, 9 * RowHeight + 8 * 4f), Top);
            Column(column, 4f);

            view.language = Stepper(t, column.transform, "settings.language");
            view.fullscreen = Stepper(t, column.transform, "settings.display");
            view.resolution = Stepper(t, column.transform, "settings.resolution");
            view.quality = Stepper(t, column.transform, "settings.quality");
            view.master = SliderRow(t, column.transform, "settings.master");
            view.music = SliderRow(t, column.transform, "settings.music");
            view.sfx = SliderRow(t, column.transform, "settings.sfx");
            view.lookSensitivity = SliderRow(t, column.transform, "settings.look");
            view.debugOnStart = Stepper(t, column.transform, "settings.debug");

            view.back = BackButton(t, panel);
            view.menu = MakeList(root, false, new List<MenuItemView>
            {
                view.language, view.fullscreen, view.resolution, view.quality, view.master, view.music, view.sfx, view.lookSensitivity, view.debugOnStart, view.back,
            });
            return root;
        }

        // ---------- Kredit ----------

        static GameObject BuildCredits(UiTheme t)
        {
            var size = new Vector2(1060f, 620f);
            var (root, panel) = Shell<CreditsView>(t, "Credits", size, "credits.title", out var view);
            var sub = TextKey(t, panel, "credits.subtitle", t.italicFont, 28f, t.muted, TextAlignmentOptions.Center);
            Place(sub.gameObject, Top, new Vector2(0f, -104f), new Vector2(size.x - 120f, 40f), Top);
            Rule(t, panel, -164f, 520f);

            const float inset = 130f;
            float width = size.x - 2f * inset;
            var nameHead = SectionHeading(t, panel, "credits.name", new Vector2(inset, -196f), width / 2f);
            var nrpHead = SectionHeading(t, panel, "credits.nrp", new Vector2(inset + width / 2f, -196f), width / 2f);
            nrpHead.alignment = TextAlignmentOptions.MidlineRight;
            nameHead.name = "Head Nama";

            for (int i = 0; i < Credits.Members.Count; i++)
            {
                var (member, nrp) = Credits.Members[i];
                float y = -240f - i * 84f;
                Label(t, panel, member, t.bodyFont, 36f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(inset, y), new Vector2(width * 0.7f, 52f));
                Label(t, panel, nrp, t.titleFont, 30f, t.brassHi, TextAlignmentOptions.MidlineRight, new Vector2(inset + width * 0.6f, y), new Vector2(width * 0.4f, 52f), 6f);
                // Spaced dots in a box taller than the line height: Truncate drops any line that doesn't fit vertically.
                var dots = Label(t, panel, string.Join(" ", new string('·', 90).ToCharArray()), t.bodyFont, 22f,
                    UiTheme.WithAlpha(t.brass, 0.5f), TextAlignmentOptions.Center, new Vector2(inset, y - 46f), new Vector2(width, 36f), 30f);
                dots.name = "Dots";
                dots.textWrappingMode = TextWrappingModes.NoWrap;
                dots.overflowMode = TextOverflowModes.Truncate;
            }

            view.back = BackButton(t, panel);
            view.menu = MakeList(root, false, new MenuItemView[] { view.back });
            return root;
        }
    }
}
