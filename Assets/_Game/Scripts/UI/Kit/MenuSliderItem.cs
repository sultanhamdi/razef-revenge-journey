using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Volume row: 0–1 slider shown as a percent; left/right step by 10%, the mouse drags it.</summary>
    public class MenuSliderItem : MenuItemView
    {
        const float StepSize = 0.1f;

        public Slider slider;
        public TMP_Text valueText;

        public event Action<float> Changed;

        /// <summary>Setting this does not raise <see cref="Changed"/>.</summary>
        public float Value
        {
            get => slider != null ? slider.value : 0f;
            set
            {
                if (slider != null) slider.SetValueWithoutNotify(Mathf.Clamp01(value));
                Refresh();
            }
        }

        void Awake()
        {
            if (slider != null) slider.onValueChanged.AddListener(v => { RaiseHovered(); Notify(); });
        }

        public override void Adjust(int dir)
        {
            if (dir == 0 || slider == null) return;
            float v = Mathf.Clamp01(Mathf.Round((Value + StepSize * Math.Sign(dir)) * 100f) / 100f);
            slider.SetValueWithoutNotify(v);
            Notify();
        }

        void Notify()
        {
            Refresh();
            Changed?.Invoke(Value);
        }

        void Refresh()
        {
            if (valueText != null) valueText.text = Mathf.RoundToInt(Value * 100f) + "%";
        }
    }
}
