using System.Linq;
using NUnit.Framework;
using Razef.UI;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    public class UiThemeTests
    {
        const string ThemePath = "Assets/_Game/Data/UiTheme.asset";

        static UiTheme LoadTheme()
        {
            var t = AssetDatabase.LoadAssetAtPath<UiTheme>(ThemePath);
            Assert.IsNotNull(t, ThemePath);
            return t;
        }

        static void AssertHex(string hex, Color actual, string name)
        {
            Assert.IsTrue(ColorUtility.TryParseHtmlString(hex, out var expected), hex);
            const float tol = 1f / 255f + 1e-4f;
            Assert.AreEqual(expected.r, actual.r, tol, name + ".r");
            Assert.AreEqual(expected.g, actual.g, tol, name + ".g");
            Assert.AreEqual(expected.b, actual.b, tol, name + ".b");
        }

        [Test]
        public void Theme_ColorsMatchSpec()
        {
            var t = LoadTheme();
            AssertHex("#060C0E", t.ink, "ink");
            AssertHex("#A88A4B", t.brass, "brass");
            AssertHex("#E8D39A", t.brassHi, "brassHi");
            AssertHex("#7FD6AD", t.potion, "potion");
            AssertHex("#E07A6A", t.rust, "rust");
            AssertHex("#D6CCB3", t.text, "text");
            AssertHex("#8A8170", t.muted, "muted");
            AssertHex("#B7AB92", t.menuIdle, "menuIdle");
            AssertHex("#F5E3AD", t.menuOn, "menuOn");
            AssertHex("#D7695A", t.danger, "danger");
            AssertHex("#E8C46A", t.victory, "victory");
            AssertHex("#B8483A", t.hpFill, "hpFill");
            AssertHex("#0C181B", t.glass, "glass");
            Assert.AreEqual(0.94f, t.glass.a, 0.01f, "glass.a");
        }

        [Test]
        public void Theme_FontsAndSpritesAssigned()
        {
            var t = LoadTheme();
            Assert.IsNotNull(t.titleFont, "titleFont");
            Assert.IsNotNull(t.titleHeavyFont, "titleHeavyFont");
            Assert.IsNotNull(t.bodyFont, "bodyFont");
            Assert.IsNotNull(t.italicFont, "italicFont");
            foreach (var f in new[] { t.titleFont, t.titleHeavyFont, t.bodyFont, t.italicFont })
                Assert.IsTrue(f.fallbackFontAssetTable != null && f.fallbackFontAssetTable.Any(x => x != null && x.name == "LiberationSans SDF"),
                    f.name + " falls back to LiberationSans SDF");

            var sprites = new (string name, Sprite s)[]
            {
                ("panel", t.panel), ("panelHighlight", t.panelHighlight), ("diamond", t.diamond), ("divider", t.divider),
                ("highlightLeft", t.highlightLeft), ("highlightCenter", t.highlightCenter), ("background", t.background),
                ("fog", t.fog), ("vignetteRed", t.vignetteRed), ("mote", t.mote), ("white", t.white), ("alchemist", t.alchemist),
            };
            foreach (var (name, s) in sprites) Assert.IsNotNull(s, name);
        }

        [Test]
        public void Theme_GoldColorsMatchSpec()
        {
            var t = LoadTheme();
            AssertHex("#FFF1C4", t.goldHi, "goldHi");
            AssertHex("#B8862E", t.goldDeep, "goldDeep");
        }

        [Test]
        public void Theme_VictorySpritesAssigned()
        {
            var t = LoadTheme();
            Assert.IsNotNull(t.rays, "rays");
            Assert.IsNotNull(t.vignetteGold, "vignetteGold");
            Assert.IsNotNull(t.laurel, "laurel");
            Assert.IsNotNull(t.ribbon, "ribbon");
            Assert.AreEqual(512f, t.rays.rect.width, "rays 512x512");
            Assert.Greater(t.laurel.rect.width, t.laurel.rect.height * 3f, "laurel crest is a wide strip");
        }

        [Test]
        public void Panel_IsNineSliced()
        {
            var t = LoadTheme();
            Assert.AreEqual(new Vector4(6, 6, 6, 6), t.panel.border, "panel");
            Assert.AreEqual(new Vector4(6, 6, 6, 6), t.panelHighlight.border, "panelHighlight");
        }
    }
}
