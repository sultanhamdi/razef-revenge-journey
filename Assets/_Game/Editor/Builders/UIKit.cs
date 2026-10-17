using System.Collections.Generic;
using Razef.Localization;
using Razef.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.Editor
{
    public enum MenuStyle
    {
        /// <summary>Main menu / settings: left-aligned label, potion bar and left-fading glow when selected.</summary>
        Left,
        /// <summary>Pause: centered label, glow fading out to both sides.</summary>
        Center,
    }

    /// <summary>
    /// Builder helpers for the "Lab Alkemis Malam" widgets (spec §2, §6), shared by every UI builder.
    /// Sizes are in reference pixels of the 1920×1080 canvas.
    /// </summary>
    public static class UIKit
    {
        public const float RowHeight = 60f;
        public const float MenuFontSize = 32f;
        /// <summary>TMP character spacing (1/100 em) used for the uppercase menu labels.</summary>
        public const float MenuSpacing = 16f;
        /// <summary>The project renders in Linear space, where a faint light overlay over a dark panel blends much
        /// brighter than the same CSS rgba() in the mockup; glow overlays use this fraction of the mockup alpha.</summary>
        public const float LinearGlow = 0.4f;

        /// <summary>The mockup's dark overlays are CSS alphas (sRGB blending); in Linear space a black overlay darkens
        /// far less. 1 − (1 − a)^2.2 gives the same perceived darkening.</summary>
        public static float CssDim(float cssAlpha) => 1f - Mathf.Pow(1f - cssAlpha, 2.2f);

        // ---------- layout ----------

        public static GameObject Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return go;
        }

        public static void Place(GameObject go, Vector2 anchor, Vector2 position, Vector2 size, Vector2? pivot = null)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot ?? new Vector2(0f, 1f);
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
        }

        public static void Stretch(RectTransform rt) => Inset(rt, 0f, 0f, 0f, 0f);

        /// <summary>Stretches to the parent with margins.</summary>
        public static RectTransform Inset(RectTransform rt, float left, float top, float right, float bottom)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(left, bottom);
            rt.offsetMax = new Vector2(-right, -top);
            return rt;
        }

        public static VerticalLayoutGroup Column(GameObject go, float spacing, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = align;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return v;
        }

        public static LayoutElement Size(GameObject go, float preferredHeight = -1f, float preferredWidth = -1f)
        {
            var le = go.GetComponent<LayoutElement>();
            if (le == null) le = go.AddComponent<LayoutElement>();
            le.preferredHeight = preferredHeight;
            le.preferredWidth = preferredWidth;
            return le;
        }

        // ---------- graphics ----------

        public static Image Img(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            img.raycastTarget = raycast;
            return img;
        }

        /// <summary>Full-screen image (background, dim overlay, vignette).</summary>
        public static Image Backdrop(Transform parent, string name, Sprite sprite, Color color, bool raycast = false)
        {
            var img = Img(parent, name, sprite, color, raycast);
            Stretch(img.rectTransform);
            return img;
        }

        /// <summary>Brass-framed glass panel (9-sliced) with the ◆ studs on its left and right edges.</summary>
        public static Image Panel(UiTheme t, Transform parent, string name, bool highlight = false, bool studs = true)
        {
            var img = Img(parent, name, highlight ? t.panelHighlight : t.panel, Color.white, raycast: true);
            img.type = Image.Type.Sliced;
            if (studs)
            {
                foreach (var x in new[] { 0f, 1f })
                {
                    var d = Diamond(t, img.transform, 14f, t.brass);
                    Place(d.gameObject, new Vector2(x, 0.5f), Vector2.zero, new Vector2(14f, 14f), new Vector2(0.5f, 0.5f));
                }
            }
            return img;
        }

        public static Image Diamond(UiTheme t, Transform parent, float size, Color color)
        {
            var img = Img(parent, "Diamond", t.diamond, color);
            img.rectTransform.sizeDelta = new Vector2(size, size);
            return img;
        }

        /// <summary>Brass rule fading out at both ends, with a ◆ in the middle.</summary>
        public static RectTransform Divider(UiTheme t, Transform parent, float width)
        {
            var root = (RectTransform)Rect("Divider", parent, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f)).transform;
            root.sizeDelta = new Vector2(width, 14f);
            var line = Img(root, "Line", t.divider, t.brass);
            line.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            line.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            line.rectTransform.sizeDelta = new Vector2(0f, 4f);
            var d = Diamond(t, root, 12f, t.brassHi);
            Place(d.gameObject, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(12f, 12f), new Vector2(0.5f, 0.5f));
            Size(root.gameObject, 14f);
            return root;
        }

        public static TextMeshProUGUI Text(UiTheme t, Transform parent, string name, string text, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions align, float spacing = 0f)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.font = font != null ? font : TMP_Settings.defaultFontAsset;
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            tmp.characterSpacing = spacing;
            // TMP's kerning pass drops characterSpacing after the first letter once the font's kerning table is loaded
            // ("M ATHGATE"), so letter-spaced caps go without kerning. Unspaced body text keeps it.
            if (spacing != 0f) tmp.fontFeatures.Clear();
            tmp.richText = true;
            tmp.raycastTarget = false;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            tmp.overflowMode = TextOverflowModes.Overflow;
            return tmp;
        }

        /// <summary>Indonesian text of <paramref name="key"/> (prefabs are saved in the default language).</summary>
        public static string IdText(string key) => Loc.Table(Language.Id).TryGetValue(key, out var v) ? v : key;

        /// <summary>Attaches a <see cref="LocalizedText"/> so the label follows the language, and shows its Indonesian text.</summary>
        public static T Localize<T>(T tmp, string key, bool upper = false, string format = null) where T : TMP_Text
        {
            var lt = tmp.gameObject.GetComponent<LocalizedText>();
            if (lt == null) lt = tmp.gameObject.AddComponent<LocalizedText>();
            lt.key = key;
            lt.upperCase = upper;
            lt.format = format;
            string value = upper ? IdText(key).ToUpperInvariant() : IdText(key);
            tmp.text = string.IsNullOrEmpty(format) ? value : string.Format(format, value);
            return tmp;
        }

        /// <summary><see cref="Text"/> showing a localized key.</summary>
        public static TextMeshProUGUI TextKey(UiTheme t, Transform parent, string key, TMP_FontAsset font, float size,
            Color color, TextAlignmentOptions align, float spacing = 0f, bool upper = false) =>
            Localize(Text(t, parent, key, "", font, size, color, align, spacing), key, upper);

        /// <summary>Shrinks the text to fit its box instead of overflowing (long build lines, card texts).</summary>
        public static T AutoSize<T>(T tmp, float min) where T : TMP_Text
        {
            tmp.fontSizeMax = tmp.fontSize;
            tmp.fontSizeMin = min;
            tmp.enableAutoSizing = true;
            return tmp;
        }

        // ---------- menu rows ----------

        /// <summary>Row root: transparent raycast target + fixed height for a VerticalLayoutGroup.</summary>
        static GameObject Row(Transform parent, string name, float height)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var hit = go.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);
            Size(go, height);
            ((RectTransform)go.transform).sizeDelta = new Vector2(0f, height);
            return go;
        }

        static void Decorate(UiTheme t, MenuItemView item, MenuStyle style)
        {
            item.theme = t;
            item.highlight = Img(item.transform, "Highlight", style == MenuStyle.Left ? t.highlightLeft : t.highlightCenter,
                UiTheme.WithAlpha(t.potion, LinearGlow));
            Stretch(item.highlight.rectTransform);
            item.highlight.transform.SetAsFirstSibling();
            item.highlight.enabled = false;
            if (style == MenuStyle.Left)
            {
                var bar = Img(item.transform, "Accent", t.white, t.potion);
                bar.rectTransform.anchorMin = new Vector2(0f, 0.12f);
                bar.rectTransform.anchorMax = new Vector2(0f, 0.88f);
                bar.rectTransform.pivot = new Vector2(0f, 0.5f);
                bar.rectTransform.sizeDelta = new Vector2(3f, 0f);
                bar.enabled = false;
                item.accent = bar;
            }
        }

        static TextMeshProUGUI MenuLabel(UiTheme t, Transform row, string key, MenuStyle style, float fontSize)
        {
            var tmp = Text(t, row, "Label", "", t.bodyFont, fontSize, t.menuIdle,
                style == MenuStyle.Left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.Midline, MenuSpacing);
            Localize(tmp, key);
            tmp.fontStyle = FontStyles.UpperCase;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            Inset(tmp.rectTransform, style == MenuStyle.Left ? 26f : 12f, 0f, 12f, 0f);
            return tmp;
        }

        /// <summary>Menu row whose label is the localized <paramref name="key"/>.</summary>
        public static MenuButtonItem MenuButton(UiTheme t, Transform parent, string key, MenuStyle style,
            float fontSize = MenuFontSize, float height = RowHeight)
        {
            var go = Row(parent, key, height);
            var item = go.AddComponent<MenuButtonItem>();
            Decorate(t, item, style);
            item.label = MenuLabel(t, go.transform, key, style, fontSize);
            return item;
        }

        const float ValueWidth = 400f;

        public static MenuStepperItem Stepper(UiTheme t, Transform parent, string key)
        {
            var go = Row(parent, key, RowHeight);
            var item = go.AddComponent<MenuStepperItem>();
            Decorate(t, item, MenuStyle.Left);
            item.label = MenuLabel(t, go.transform, key, MenuStyle.Left, MenuFontSize - 4f);
            item.label.rectTransform.offsetMax = new Vector2(-ValueWidth, 0f);

            var value = Text(t, go.transform, "Value", "", t.bodyFont, MenuFontSize - 2f, t.text, TextAlignmentOptions.Midline);
            value.textWrappingMode = TextWrappingModes.NoWrap;
            AutoSize(value, 18f);
            RightBox(value.rectTransform, ValueWidth, 0f);
            item.valueText = value;
            item.prev = HitButton(value.transform, "Prev", 0f, 0.3f);
            item.next = HitButton(value.transform, "Next", 0.7f, 1f);
            return item;
        }

        public static MenuSliderItem SliderRow(UiTheme t, Transform parent, string key)
        {
            var go = Row(parent, key, RowHeight);
            var item = go.AddComponent<MenuSliderItem>();
            Decorate(t, item, MenuStyle.Left);
            item.label = MenuLabel(t, go.transform, key, MenuStyle.Left, MenuFontSize - 4f);
            item.label.rectTransform.offsetMax = new Vector2(-ValueWidth, 0f);

            const float percentWidth = 90f, handle = 20f;
            var root = (RectTransform)Rect("Slider", go.transform, Vector2.zero, Vector2.one).transform;
            RightBox(root, ValueWidth - percentWidth - 20f, percentWidth + 20f);
            var hit = root.gameObject.AddComponent<Image>();
            hit.color = new Color(1f, 1f, 1f, 0f);

            var track = Img(root, "Track", t.white, UiTheme.WithAlpha(t.brass, 0.45f));
            HorizontalBar(track.rectTransform, handle / 2f, 3f);
            var fillArea = (RectTransform)Rect("Fill Area", root, Vector2.zero, Vector2.one).transform;
            HorizontalBar(fillArea, handle / 2f, 3f);
            var fill = Img(fillArea, "Fill", t.white, t.potion);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = new Vector2(0f, 1f);
            fill.rectTransform.sizeDelta = Vector2.zero;
            // Zero-height slide area: Slider anchors the handle to the area's full height, so the knob's size
            // must come from its own sizeDelta alone.
            var handleArea = (RectTransform)Rect("Handle Slide Area", root, Vector2.zero, Vector2.one).transform;
            HorizontalBar(handleArea, handle / 2f, 0f);
            var knob = Diamond(t, handleArea, handle, t.brassHi);
            knob.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            knob.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            knob.rectTransform.sizeDelta = new Vector2(handle, handle);

            var slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform;
            slider.handleRect = knob.rectTransform;
            slider.targetGraphic = knob;
            slider.direction = Slider.Direction.LeftToRight;
            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.transition = Selectable.Transition.None;
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            item.slider = slider;

            var percent = Text(t, go.transform, "Value", "", t.titleFont, MenuFontSize - 8f, t.text, TextAlignmentOptions.MidlineRight);
            percent.textWrappingMode = TextWrappingModes.NoWrap;
            RightBox(percent.rectTransform, percentWidth, 12f);
            item.valueText = percent;
            return item;
        }

        /// <summary>Bordered button for the end screen: primary = brass border on a faint potion fill.</summary>
        public static MenuButtonItem ActionButton(UiTheme t, Transform parent, string key, bool primary, float width = 300f)
        {
            var go = new GameObject(key, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var fill = go.AddComponent<Image>();
            fill.sprite = t.white;
            fill.color = primary ? UiTheme.WithAlpha(t.potion, 0.08f * LinearGlow) : new Color(1f, 1f, 1f, 0f);
            Size(go, 64f, width);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, 64f);

            var item = go.AddComponent<MenuButtonItem>();
            item.theme = t;
            item.highlight = Img(go.transform, "Highlight", t.white, UiTheme.WithAlpha(t.potion, 0.14f * LinearGlow));
            Stretch(item.highlight.rectTransform);
            item.highlight.enabled = false;
            Frame(t, go.transform, primary ? t.brass : UiTheme.WithAlpha(t.brass, 0.5f));

            var tmp = Localize(Text(t, go.transform, "Label", "", t.bodyFont, 28f, t.menuIdle, TextAlignmentOptions.Midline, MenuSpacing), key);
            tmp.fontStyle = FontStyles.UpperCase;
            tmp.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(tmp.rectTransform);
            item.label = tmp;
            return item;
        }

        public static MenuList MakeList(GameObject go, bool horizontal, IEnumerable<MenuItemView> items)
        {
            var list = go.AddComponent<MenuList>();
            list.horizontal = horizontal;
            list.items = new List<MenuItemView>(items);
            return list;
        }

        // ---------- internals ----------

        static void RightBox(RectTransform rt, float width, float rightMargin)
        {
            rt.anchorMin = new Vector2(1f, 0f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(1f, 0.5f);
            rt.sizeDelta = new Vector2(width, 0f);
            rt.anchoredPosition = new Vector2(-rightMargin, 0f);
        }

        static void HorizontalBar(RectTransform rt, float inset, float height)
        {
            rt.anchorMin = new Vector2(0f, 0.5f);
            rt.anchorMax = new Vector2(1f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = new Vector2(inset, -height / 2f);
            rt.offsetMax = new Vector2(-inset, height / 2f);
        }

        static Button HitButton(Transform parent, string name, float xMin, float xMax)
        {
            var img = Img(parent, name, null, new Color(1f, 1f, 1f, 0f), raycast: true);
            img.rectTransform.anchorMin = new Vector2(xMin, 0f);
            img.rectTransform.anchorMax = new Vector2(xMax, 1f);
            img.rectTransform.offsetMin = Vector2.zero;
            img.rectTransform.offsetMax = Vector2.zero;
            var b = img.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            b.transition = Selectable.Transition.None;
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            return b;
        }

        /// <summary>A thin rectangular border (four 1.5 px lines) inside <paramref name="parent"/>.</summary>
        public static void Frame(UiTheme t, Transform parent, Color color)
        {
            Edge(parent, t, color, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 1f)); // top
            Edge(parent, t, color, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f)); // bottom
            Edge(parent, t, color, new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0f)); // left
            Edge(parent, t, color, new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0f)); // right
        }

        /// <summary>1 px border line along one side; <paramref name="grow"/> says which axis is 1 px thick.</summary>
        static void Edge(Transform parent, UiTheme t, Color color, Vector2 min, Vector2 max, Vector2 grow)
        {
            var img = Img(parent, "Edge", t.white, color);
            var rt = img.rectTransform;
            rt.anchorMin = min;
            rt.anchorMax = max;
            rt.pivot = new Vector2(min.x, min.y);
            rt.sizeDelta = new Vector2(grow.x > 0f ? 1.5f : 0f, grow.y > 0f ? 1.5f : 0f);
            rt.anchoredPosition = Vector2.zero;
        }
    }
}
