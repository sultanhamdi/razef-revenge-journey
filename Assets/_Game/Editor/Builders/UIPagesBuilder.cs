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

        static (GameObject root, Transform panel) Shell<T>(UiTheme t, string name, Vector2 size, string title, out T view)
            where T : MenuPageView
        {
            var root = new GameObject(name, typeof(RectTransform));
            Stretch((RectTransform)root.transform);
            root.AddComponent<CanvasGroup>();
            view = root.AddComponent<T>();

            var panel = Panel(t, root.transform, "Panel");
            Place(panel.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, size, new Vector2(0.5f, 0.5f));

            var heading = Text(t, panel.transform, "Title", title, t.titleFont, 44f, t.brassHi, TextAlignmentOptions.Center, 30f);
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
            var back = MenuButton(t, panel, "KEMBALI", MenuStyle.Center);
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

        static TextMeshProUGUI SectionHeading(UiTheme t, Transform parent, string text, Vector2 pos, float width)
        {
            var tmp = Label(t, parent, text, t.bodyFont, 22f, t.muted, TextAlignmentOptions.MidlineLeft, pos, new Vector2(width, 32f), 22f);
            tmp.fontStyle = FontStyles.UpperCase;
            return tmp;
        }

        // ---------- Cara Main ----------

        static readonly (string key, string what)[] Controls =
        {
            ("WASD", "Bergerak"),
            ("Mouse", "Membidik"),
            ("Klik kiri", "Menyerang"),
            ("Space", "Dodge"),
            ("E", "Altar Grimoire"),
            ("1–4", "Pilih kartu MathGate"),
            ("Esc", "Jeda"),
            ("F1", "AI Debug"),
        };

        static readonly string[] Flow =
        {
            "Safe Room: pilih senjata awal",
            "Kalahkan semua musuh",
            "Altar Grimoire / MathGate",
            "Pintu ke level berikutnya",
        };

        static readonly string[] Numerals = { "I", "II", "III", "IV" };

        static GameObject BuildHowToPlay(UiTheme t)
        {
            var size = new Vector2(1280f, 780f);
            var (root, panel) = Shell<HowToPlayView>(t, "HowToPlay", size, "CARA MAIN", out var view);
            Rule(t, panel, -124f, 560f);

            const float leftX = 90f, rightX = 690f, colW = 500f, top = -160f;
            SectionHeading(t, panel, "KONTROL", new Vector2(leftX, top), colW);
            for (int i = 0; i < Controls.Length; i++)
            {
                float y = top - 50f - i * 50f;
                Label(t, panel, Controls[i].key, t.titleFont, 24f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(leftX, y), new Vector2(170f, 44f));
                Label(t, panel, Controls[i].what, t.bodyFont, 29f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(leftX + 180f, y), new Vector2(colW - 180f, 44f));
            }

            var split = Img(panel, "Split", t.white, UiTheme.WithAlpha(t.brass, 0.25f));
            Place(split.gameObject, new Vector2(0.5f, 1f), new Vector2(0f, top - 4f), new Vector2(1f, 440f), Top);

            SectionHeading(t, panel, "ALUR", new Vector2(rightX, top), colW);
            for (int i = 0; i < Flow.Length; i++)
            {
                float y = top - 48f - i * 44f;
                Label(t, panel, Numerals[i], t.titleFont, 22f, t.potion, TextAlignmentOptions.MidlineLeft, new Vector2(rightX, y), new Vector2(56f, 40f));
                Label(t, panel, Flow[i], t.bodyFont, 27f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(rightX + 60f, y), new Vector2(colW - 60f, 40f));
            }

            float legendTop = top - 48f - Flow.Length * 44f - 30f;
            SectionHeading(t, panel, "LEGENDA F1", new Vector2(rightX, legendTop), colW);
            var legend = new (Color color, bool dot, string text)[]
            {
                (UiTheme.Hex(0xF2D04A), false, "Kuning — FOV (jarak pandang)"),
                (UiTheme.Hex(0xE0483C), false, "Merah — Line of Sight ke pemain"),
                (UiTheme.Hex(0x4FD3E0), false, "Cyan — jalur NavMesh"),
                (t.text, false, "Teks — State, Target, skor utility"),
                (UiTheme.Hex(0x5BD47A), true, "Bola hijau / merah — cover aman / terlihat"),
            };
            for (int i = 0; i < legend.Length; i++)
            {
                float y = legendTop - 46f - i * 40f;
                var (color, dot, text) = legend[i];
                var swatch = dot ? Diamond(t, panel, 14f, color) : Img(panel, "Swatch", t.white, color);
                Place(swatch.gameObject, new Vector2(0f, 1f), new Vector2(rightX + 4f, y - 13f), dot ? new Vector2(14f, 14f) : new Vector2(30f, 5f), new Vector2(0f, 0.5f));
                if (dot)
                {
                    var red = Diamond(t, panel, 14f, UiTheme.Hex(0xE0483C));
                    Place(red.gameObject, new Vector2(0f, 1f), new Vector2(rightX + 22f, y - 13f), new Vector2(14f, 14f), new Vector2(0f, 0.5f));
                }
                Label(t, panel, text, t.bodyFont, 25f, t.text, TextAlignmentOptions.MidlineLeft, new Vector2(rightX + 60f, y), new Vector2(colW - 60f, 36f));
            }

            view.back = BackButton(t, panel);
            view.menu = MakeList(root, false, new MenuItemView[] { view.back });
            return root;
        }

        // ---------- Pengaturan ----------

        static GameObject BuildSettings(UiTheme t)
        {
            var size = new Vector2(1060f, 780f);
            var (root, panel) = Shell<SettingsView>(t, "Settings", size, "PENGATURAN", out var view);
            Rule(t, panel, -124f, 520f);

            var column = Rect("Rows", panel, Vector2.zero, Vector2.one);
            Place(column, Top, new Vector2(0f, -156f), new Vector2(size.x - 140f, 7 * RowHeight + 6 * 4f), Top);
            Column(column, 4f);

            view.fullscreen = Stepper(t, column.transform, "LAYAR");
            view.resolution = Stepper(t, column.transform, "RESOLUSI");
            view.quality = Stepper(t, column.transform, "KUALITAS GRAFIS");
            view.master = SliderRow(t, column.transform, "VOLUME UTAMA");
            view.music = SliderRow(t, column.transform, "MUSIK");
            view.sfx = SliderRow(t, column.transform, "EFEK");
            view.debugOnStart = Stepper(t, column.transform, "AI DEBUG (F1) SAAT MULAI");

            var hint = Text(t, panel, "Hint", "Musik dan efek belum terdengar di prototype ini.", t.italicFont, 22f, t.muted, TextAlignmentOptions.Center);
            Place(hint.gameObject, Bottom, new Vector2(0f, 104f), new Vector2(size.x - 140f, 30f), Bottom);

            view.back = BackButton(t, panel);
            view.menu = MakeList(root, false, new List<MenuItemView>
            {
                view.fullscreen, view.resolution, view.quality, view.master, view.music, view.sfx, view.debugOnStart, view.back,
            });
            return root;
        }

        // ---------- Kredit ----------

        static GameObject BuildCredits(UiTheme t)
        {
            var size = new Vector2(1060f, 700f);
            var (root, panel) = Shell<CreditsView>(t, "Credits", size, "KREDIT", out var view);
            var sub = Text(t, panel, "Subtitle", "ETS Gim Cerdas — Razef's Revenge Journey", t.italicFont, 28f, t.muted, TextAlignmentOptions.Center);
            Place(sub.gameObject, Top, new Vector2(0f, -104f), new Vector2(size.x - 120f, 40f), Top);
            Rule(t, panel, -164f, 520f);

            const float inset = 130f;
            float width = size.x - 2f * inset;
            var nameHead = SectionHeading(t, panel, "NAMA", new Vector2(inset, -196f), width / 2f);
            var nrpHead = SectionHeading(t, panel, "NRP", new Vector2(inset + width / 2f, -196f), width / 2f);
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

            var font = Text(t, panel, "FontCredit", Credits.FontCredit, t.italicFont, 24f, t.muted, TextAlignmentOptions.Center);
            Place(font.gameObject, Bottom, new Vector2(0f, 112f), new Vector2(size.x - 120f, 34f), Bottom);

            view.back = BackButton(t, panel);
            view.menu = MakeList(root, false, new MenuItemView[] { view.back });
            return root;
        }
    }
}
