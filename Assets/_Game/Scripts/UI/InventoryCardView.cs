using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Localization;
using Razef.Progression;
using Razef.Stats;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>One weapon slot of the inventory (spec 2026-12-12): icon, name, final stats and its buffs, or the empty
    /// reserve. The view owns the highlight; the card only draws it and reports the pointer.</summary>
    public class InventoryCardView : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerClickHandler
    {
        [Serializable]
        public class BuffRow
        {
            public GameObject root;
            public Image icon;
            public TMP_Text title;
            public TMP_Text effect;
        }

        public UiTheme theme;
        public Image frame;
        public Image glow;
        [Tooltip("Everything about the weapon; hidden while the slot is empty.")] public GameObject content;
        [Tooltip("\"Kosong\" and its explanation.")] public GameObject empty;
        public Image icon;
        public TMP_Text nameText;
        [Tooltip("\"Enter / Klik · Pegang\", only on the reserve card.")] public TMP_Text holdText;
        [Tooltip("The weapon's special technique, one line.")] public TMP_Text techniqueText;
        public TMP_Text statLabels;
        public TMP_Text statValues;
        public TMP_Text noBuffsText;
        public BuffRow[] buffRows = new BuffRow[0];

        public event Action<InventoryCardView> Hovered;
        public event Action<InventoryCardView> Clicked;

        /// <summary>Fills the card; a null weapon shows the empty slot.</summary>
        public void Set(WeaponDefinition weapon, IReadOnlyList<BuffDefinition> buffs)
        {
            content.SetActive(weapon != null);
            empty.SetActive(weapon == null);
            if (weapon == null) return;

            icon.sprite = weapon.icon;
            icon.enabled = weapon.icon != null;
            nameText.text = Loc.WeaponName(weapon);
            techniqueText.text = Loc.WeaponTechnique(weapon);

            var lines = StatPreview.Sheet(StatCalculator.Compute(weapon, buffs), StatCalculator.Compute(weapon, null));
            statLabels.text = string.Join("\n", lines.Select(l => l.Label));
            statValues.text = string.Join("\n", lines.Select(l => Tint(l.Value, l.Change)));

            var stacks = RunText.BuffStacks(buffs);
            noBuffsText.gameObject.SetActive(stacks.Count == 0);
            for (int i = 0; i < buffRows.Length; i++)
            {
                var row = buffRows[i];
                bool used = i < stacks.Count;
                row.root.SetActive(used);
                if (!used) continue;
                var (buff, count) = stacks[i];
                row.icon.sprite = buff.icon;
                row.icon.enabled = buff.icon != null;
                row.title.text = RunText.BuffTitle(buff, count);
                row.effect.text = Loc.BuffBenefit(buff) + RunText.Separator + Tint(Loc.BuffTradeoff(buff), -1);
            }
        }

        string Tint(string text, int change) =>
            change == 0 ? text : $"<color=#{ColorUtility.ToHtmlStringRGB(change > 0 ? theme.potion : theme.rust)}>{text}</color>";

        public void SetHighlighted(bool on)
        {
            frame.sprite = on ? theme.panelHighlight : theme.panel;
            if (glow != null) glow.enabled = on;
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (!MenuItemView.IsStationary(eventData)) Hovered?.Invoke(this);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!MenuItemView.IsStationary(eventData)) Hovered?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            Clicked?.Invoke(this);
        }
    }
}
