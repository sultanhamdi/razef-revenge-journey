using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Settings row that cycles through options: left/right, Enter (+1), or the ‹ › hit areas.</summary>
    public class MenuStepperItem : MenuItemView
    {
        public TMP_Text valueText;
        [Tooltip("Transparent hit area over the ‹ arrow.")] public Button prev;
        [Tooltip("Transparent hit area over the › arrow.")] public Button next;

        readonly List<string> options = new List<string>();

        public int Index { get; private set; }
        public event Action<int> Changed;

        void Awake()
        {
            if (prev != null) prev.onClick.AddListener(() => { RaiseHovered(); if (Available) Adjust(-1); });
            if (next != null) next.onClick.AddListener(() => { RaiseHovered(); if (Available) Adjust(+1); });
        }

        /// <summary>Replaces the options without raising <see cref="Changed"/>.</summary>
        public void SetOptions(IReadOnlyList<string> values, int index)
        {
            options.Clear();
            if (values != null) options.AddRange(values);
            Index = options.Count == 0 ? 0 : Mathf.Clamp(index, 0, options.Count - 1);
            Refresh();
        }

        public override void Activate() => Adjust(+1);

        public override void Adjust(int dir)
        {
            if (dir == 0 || options.Count < 2) return;
            Index = OptionCycle.Step(Index, options.Count, dir);
            Refresh();
            Changed?.Invoke(Index);
        }

        void Refresh()
        {
            if (valueText != null) valueText.text = options.Count > 0 ? $"‹  {options[Index]}  ›" : "";
        }
    }
}
