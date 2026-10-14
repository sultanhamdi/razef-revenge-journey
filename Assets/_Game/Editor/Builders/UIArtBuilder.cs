using System;
using System.Collections.Generic;
using System.IO;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;
using Object = UnityEngine.Object;

namespace Razef.Editor
{
    /// <summary>
    /// Generates the UI sprites (PNG, spec §2), imports the alchemist silhouette, makes the TMP font assets
    /// (dynamic, LiberationSans SDF fallback) and writes <see cref="UiTheme"/>. Idempotent: PNGs are rewritten
    /// with the same bytes, existing font assets are kept so their references survive.
    /// </summary>
    public static class UIArtBuilder
    {
        public const string ArtDir = "Assets/_Game/Art/UI";
        public const string FontDir = "Assets/_Game/Art/Fonts";
        const string FallbackFontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";

        // Pre-filled so the atlases start useful (ASCII + the punctuation the copy uses); anything else is added
        // on demand from the source font, then from the fallback.
        const string Prefill = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~·—–’“”…×";

        static readonly Vector4 PanelBorder = new Vector4(6, 6, 6, 6);

        [MenuItem("Razef/Build/UI Art")]
        static void BuildMenu() => BuildAll();

        public static void BuildAll()
        {
            BuilderUtil.EnsureFolder(ArtDir);
            var spec = ScriptableObject.CreateInstance<UiTheme>(); // field initializers hold the spec palette
            try
            {
                var theme = BuilderUtil.LoadOrCreate<UiTheme>(UiTheme.AssetPath, true, out _);
                EditorUtility.CopySerialized(spec, theme);
                theme.name = Path.GetFileNameWithoutExtension(UiTheme.AssetPath);

                theme.panel = MakeSprite("panel", 64, 64, (x, y) => Panel(spec, x, y, 64, spec.brass, 0.4f), PanelBorder);
                theme.panelHighlight = MakeSprite("panel_highlight", 64, 64, (x, y) => Panel(spec, x, y, 64, spec.potion, 0.6f), PanelBorder);
                theme.diamond = MakeSprite("diamond", 16, 16, Diamond);
                theme.divider = MakeSprite("divider", 256, 4, Divider);
                theme.highlightLeft = MakeSprite("highlight_left", 256, 8, (x, y) => White(0.16f * (1f - Mathf.Clamp01(U(x, 256) / 0.8f))));
                theme.highlightCenter = MakeSprite("highlight_center", 256, 8, (x, y) => White(0.16f * (1f - Mathf.Abs(2f * U(x, 256) - 1f))));
                theme.background = MakeSprite("background", 512, 288, Background);
                theme.fog = MakeSprite("fog", 4, 128, Fog);
                theme.vignetteRed = MakeSprite("vignette_red", 256, 256, VignetteRed);
                // 9-sliced too: stretched as a Sliced image it becomes the soft glow behind a highlighted card.
                theme.mote = MakeSprite("mote", 16, 16, Mote, new Vector4(7, 7, 7, 7));
                theme.white = MakeSprite("white", 4, 4, (x, y) => Color.white);
                theme.alchemist = ImportSprite($"{ArtDir}/alchemist.png", Vector4.zero, compress: true);

                var fallback = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackFontPath);
                if (fallback == null) throw new InvalidOperationException("Missing " + FallbackFontPath + " (import TMP Essentials).");
                theme.titleFont = FontAsset("Cinzel-700", fallback);
                theme.titleHeavyFont = FontAsset("Cinzel-900", fallback);
                theme.bodyFont = FontAsset("CormorantGaramond-600", fallback);
                theme.italicFont = FontAsset("CormorantGaramond-600-italic", fallback);

                EditorUtility.SetDirty(theme);
                AssetDatabase.SaveAssets();
            }
            finally { Object.DestroyImmediate(spec); }
        }

        // ---------- pixel recipes ----------

        static float U(int x, int w) => (x + 0.5f) / w;
        static Color White(float a) => new Color(1f, 1f, 1f, a);

        /// <summary>1 px brass edge, ink gap, a 1 px inner line inset 4 px (<paramref name="line"/> at
        /// <paramref name="lineAlpha"/> over glass), glass fill.</summary>
        static Color Panel(UiTheme t, int x, int y, int size, Color line, float lineAlpha)
        {
            int d = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
            if (d == 0) return t.brass;
            if (d < 4) return UiTheme.WithAlpha(t.ink, 0.97f);
            var glassOpaque = UiTheme.WithAlpha(t.glass, 1f);
            if (d == 4) return UiTheme.WithAlpha(Color.Lerp(glassOpaque, line, lineAlpha), t.glass.a);
            return t.glass;
        }

        static Color Diamond(int x, int y)
        {
            float l1 = Mathf.Abs(x + 0.5f - 8f) + Mathf.Abs(y + 0.5f - 8f);
            return White(Mathf.Clamp01((7f - l1) / Mathf.Sqrt(2f) + 0.5f));
        }

        static Color Divider(int x, int y)
        {
            float t = U(x, 256);
            float fade = Mathf.Clamp01(Mathf.Min(t, 1f - t) / 0.2f);
            return White(y == 1 || y == 2 ? fade : 0f);
        }

        /// <summary>CSS <c>radial-gradient(ellipse at 72% 45%, #17383D 0%, #0B1A1D 38%, #050A0B 75%)</c>
        /// (farthest-corner sizing), lightly dithered against banding.</summary>
        static Color Background(int x, int y)
        {
            const int w = 512, h = 288;
            float cx = 0.72f * w, cy = 0.45f * h; // y measured from the top, like CSS
            float py = h - 1 - y;
            float rx = Mathf.Max(cx, w - cx), ry = Mathf.Max(cy, h - cy);
            float dx = (x + 0.5f - cx) / rx, dy = (py + 0.5f - cy) / ry;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
            Color c = d <= 0.38f
                ? Color.Lerp(UiTheme.Hex(0x17383D), UiTheme.Hex(0x0B1A1D), d / 0.38f)
                : Color.Lerp(UiTheme.Hex(0x0B1A1D), UiTheme.Hex(0x050A0B), Mathf.Clamp01((d - 0.38f) / 0.37f));
            float n = (Hash(x, y) - 0.5f) / 255f;
            return new Color(c.r + n, c.g + n, c.b + n, 1f);
        }

        /// <summary>Top to bottom: transparent → rgba(30,70,70,.35) at 60% → rgba(5,10,11,.95).</summary>
        static Color Fog(int x, int y)
        {
            float t = 1f - (y + 0.5f) / 128f;
            var mid = new Color(30 / 255f, 70 / 255f, 70 / 255f, 0.35f);
            var end = new Color(5 / 255f, 10 / 255f, 11 / 255f, 0.95f);
            return t < 0.6f ? UiTheme.WithAlpha(mid, 0.35f * t / 0.6f) : Color.Lerp(mid, end, (t - 0.6f) / 0.4f);
        }

        /// <summary>CSS <c>radial-gradient(ellipse at 50% 50%, transparent 30%, rgba(80,10,6,.35) 100%)</c>.</summary>
        static Color VignetteRed(int x, int y)
        {
            float dx = (x + 0.5f - 128f) / 128f, dy = (y + 0.5f - 128f) / 128f;
            float d = Mathf.Sqrt(dx * dx + dy * dy) / Mathf.Sqrt(2f);
            return new Color(80 / 255f, 10 / 255f, 6 / 255f, 0.35f * Mathf.Clamp01((d - 0.3f) / 0.7f));
        }

        static Color Mote(int x, int y)
        {
            float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f;
            float k = 1f - Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / 8f);
            return White(k * k);
        }

        /// <summary>Deterministic 0..1 noise so rebuilt PNGs are byte-identical.</summary>
        static float Hash(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
        }

        // ---------- files and importers ----------

        static Sprite MakeSprite(string name, int w, int h, Func<int, int, Color> pixel, Vector4 border = default)
        {
            string path = $"{ArtDir}/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var px = new Color[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[y * w + x] = pixel(x, y);
            tex.SetPixels(px);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return ImportSprite(path, border, compress: false);
        }

        static Sprite ImportSprite(string path, Vector4 border, bool compress)
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            if (ti == null) throw new InvalidOperationException("No texture at " + path);
            ti.textureType = TextureImporterType.Sprite;
            var s = new TextureImporterSettings();
            ti.ReadTextureSettings(s);
            s.spriteMode = (int)SpriteImportMode.Single;
            s.spriteMeshType = SpriteMeshType.FullRect;
            s.spriteBorder = border;
            s.mipmapEnabled = false;
            s.filterMode = FilterMode.Bilinear;
            s.wrapMode = TextureWrapMode.Clamp;
            s.alphaIsTransparency = true;
            s.sRGBTexture = true;
            ti.SetTextureSettings(s);
            ti.textureCompression = compress ? TextureImporterCompression.CompressedHQ : TextureImporterCompression.Uncompressed;
            ti.maxTextureSize = 2048;
            ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Loads <c>{name} SDF.asset</c> or creates it from <c>{name}.ttf</c> (dynamic SDF, 1024² atlas).
        /// Always (re)sets the fallback so missing glyphs (→, −) render from LiberationSans.</summary>
        static TMP_FontAsset FontAsset(string name, TMP_FontAsset fallback)
        {
            string path = $"{FontDir}/{name} SDF.asset";
            var fa = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(path);
            if (fa == null)
            {
                var font = AssetDatabase.LoadAssetAtPath<Font>($"{FontDir}/{name}.ttf");
                if (font == null) throw new InvalidOperationException($"Missing {FontDir}/{name}.ttf");
                fa = TMP_FontAsset.CreateFontAsset(font, 90, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);
                fa.name = name + " SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = name + " SDF Atlas";
                AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = name + " SDF Material";
                AssetDatabase.AddObjectToAsset(fa.material, fa);
                fa.TryAddCharacters(Prefill, out _);
            }
            fa.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            EditorUtility.SetDirty(fa);
            return fa;
        }
    }
}
