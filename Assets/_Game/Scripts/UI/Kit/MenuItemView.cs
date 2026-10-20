using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>
    /// One row of a <see cref="MenuList"/>. The list owns selection; the row only draws it (label color, highlight,
    /// accent bar) and reports hover. The row's root needs a raycastable graphic for pointer events.
    /// </summary>
    public abstract class MenuItemView : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerDownHandler, IPointerClickHandler
    {
        public UiTheme theme;
        public TMP_Text label;
        [Tooltip("Shown only while selected (gradient behind the row).")] public Image highlight;
        [Tooltip("Optional extra mark shown while selected (e.g. the potion bar of the main menu).")] public Graphic accent;
        public bool interactable = true;

        public event Action<MenuItemView> Hovered;

        bool pressedWhileAvailable;

        /// <summary>Visible and enabled. (Not <c>isActiveAndEnabled</c>: that is false for every row in EditMode.)</summary>
        public bool Available => this != null && gameObject.activeInHierarchy && enabled && interactable;

        public virtual void SetSelected(bool on)
        {
            if (label != null && theme != null)
                label.color = !interactable ? theme.muted : on ? theme.menuOn : theme.menuIdle;
            if (highlight != null) highlight.enabled = on;
            if (accent != null) accent.enabled = on;
        }

        public virtual void Activate() { }

        public virtual void Adjust(int dir) { }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (IsStationary(eventData)) return;
            Hovered?.Invoke(this);
        }

        /// <summary>uGUI also sends "enter" when a row appears under a pointer that hasn't moved (the aim cursor rests
        /// mid-screen, right where the pause rows open). Only real movement counts as hover, so the menu keeps its
        /// default row and a reflexive Enter can't hit Ulang Run.</summary>
        public static bool IsStationary(PointerEventData eventData) => eventData != null && eventData.delta == Vector2.zero;

        /// <summary>The pointer that rested on a row when the menu opened selects it as soon as it moves.</summary>
        public void OnPointerMove(PointerEventData eventData)
        {
            if (!IsStationary(eventData)) Hovered?.Invoke(this);
        }

        /// <summary>A click only counts if the row was already usable when it was pressed: the click that skips the
        /// Victory reveal is pressed while the buttons are inactive and released after they wake up.</summary>
        public void OnPointerDown(PointerEventData eventData) => pressedWhileAvailable = Available;

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData != null && eventData.button != PointerEventData.InputButton.Left) return;
            Hovered?.Invoke(this);
            bool armed = pressedWhileAvailable;
            pressedWhileAvailable = false;
            if (!armed || !Available) return;
            MenuList.PlaySubmitSound();
            Activate();
        }

        /// <summary>For child widgets (stepper arrows, slider) that swallow the pointer before the row sees it.</summary>
        protected void RaiseHovered() => Hovered?.Invoke(this);
    }
}
