using TMPro;
using UnityEngine;

namespace Razef.Localization
{
    /// <summary>A static label (title, menu row, column heading): shows <see cref="Loc.T(string)"/> of its key and
    /// re-renders when the language changes.</summary>
    [RequireComponent(typeof(TMP_Text))]
    public class LocalizedText : MonoBehaviour
    {
        public string key;
        public bool upperCase;
        [Tooltip("Optional string.Format template with {0} for the text, e.g. a rich-text prefix.")] public string format;

        TMP_Text text;

        void OnEnable()
        {
            Refresh();
            Loc.Changed += Refresh;
        }

        void OnDisable() => Loc.Changed -= Refresh;

        public void Refresh()
        {
            if (text == null) text = GetComponent<TMP_Text>();
            string value = Loc.T(key);
            if (upperCase) value = value.ToUpperInvariant();
            text.text = string.IsNullOrEmpty(format) ? value : string.Format(format, value);
        }
    }
}
