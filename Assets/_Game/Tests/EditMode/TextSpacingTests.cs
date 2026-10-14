using NUnit.Framework;
using Razef.Editor;
using Razef.UI;
using TMPro;
using UnityEngine;

namespace Razef.Tests
{
    public class TextSpacingTests
    {
        /// <summary>Found during verification: with the font's kerning table loaded, TMP's kerning pass drops
        /// characterSpacing after the first letter ("M ATHGATE"). Letter-spaced UI text must space every gap.</summary>
        [Test]
        public void LetterSpacedText_SpacesEveryGap()
        {
            var theme = UiTheme.Load();
            var root = new GameObject("SpacingTest", typeof(RectTransform));
            try
            {
                const string word = "MATHGATE";
                const float size = 42f, spacing = 30f;
                var spaced = UIKit.Text(theme, root.transform, "Spaced", word, theme.titleFont, size, Color.white, TextAlignmentOptions.Center, spacing);
                var plain = UIKit.Text(theme, root.transform, "Plain", word, theme.titleFont, size, Color.white, TextAlignmentOptions.Center, 0f);
                float extra = spaced.GetPreferredValues(word).x - plain.GetPreferredValues(word).x;
                float expected = (word.Length - 1) * spacing / 100f * size; // 7 gaps × 0.30 em
                Assert.Greater(extra, expected * 0.8f, $"letter spacing added {extra:F1} px, expected about {expected:F1}");
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
