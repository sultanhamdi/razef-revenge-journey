using System;
using Razef.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>
    /// One MathGate / Safe Room card (spec §5.3), every line centered: numeral, initial in a diamond, name, kind,
    /// benefit, trade-off (rust), rule, then the stats that change ("Label lama → baru", potion up / rust down).
    /// Hover or keyboard highlight raises it 6 px and turns the inner line green.
    /// </summary>
    public class ChoiceCardView : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerClickHandler
    {
        const float RaisePixels = 6f;
        static readonly Color WeaponFrameTint = new Color(0.82f, 0.96f, 0.88f);

        public UiTheme theme;
        [Tooltip("Moves up when highlighted (the root stays where the layout put it).")] public RectTransform body;
        public Image frame;
        public Image glow;
        public TMP_Text numeral;
        public TMP_Text iconLetter;
        public TMP_Text nameText;
        public TMP_Text kindText;
        public TMP_Text benefitText;
        public TMP_Text tradeoffText;
        public TMP_Text statsText;

        Action onClick;

        public event Action<ChoiceCardView> Hovered;

        public void Set(int index, ChoiceOption option, PlayerBuild build, Action clicked)
        {
            onClick = clicked;
            numeral.text = RunText.Roman(index);
            nameText.text = option.DisplayName;
            iconLetter.text = string.IsNullOrEmpty(option.DisplayName) ? "" : option.DisplayName.Substring(0, 1).ToUpperInvariant();
            kindText.text = RunText.CardKind(option, build);
            benefitText.text = RunText.CardBenefit(option, build);
            tradeoffText.text = RunText.CardTradeoff(option, build);
            statsText.text = RunText.Stats(StatPreview.Diff(build.Stats, ChoiceGenerator.Preview(build, option)), theme.potion, theme.rust);
            frame.color = option.Kind == ChoiceKind.NewWeapon ? WeaponFrameTint : Color.white;
            SetHighlighted(false);
        }

        public void SetHighlighted(bool on)
        {
            frame.sprite = on ? theme.panelHighlight : theme.panel;
            if (glow != null) glow.enabled = on;
            if (body != null) body.anchoredPosition = new Vector2(0f, on ? RaisePixels : 0f);
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (MenuItemView.IsStationary(eventData)) return;
            Hovered?.Invoke(this);
        }

        public void OnPointerMove(PointerEventData eventData)
        {
            if (!MenuItemView.IsStationary(eventData)) Hovered?.Invoke(this);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            onClick?.Invoke();
        }
    }
}
