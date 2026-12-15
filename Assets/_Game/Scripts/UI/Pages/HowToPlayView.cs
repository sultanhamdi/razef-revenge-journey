using System;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>"Cara Main" page: controls, weapon techniques, game loop and the F1 legend (spec §5.5). Opened from the
    /// main menu's Mulai it is a start screen: MULAI beside KEMBALI (<see cref="SetStartMode"/>); elsewhere only KEMBALI.</summary>
    public class HowToPlayView : MenuPageView
    {
        /// <summary>Where KEMBALI and MULAI sit, left and right of the centre, in start mode.</summary>
        public const float StartModeOffset = 200f;

        [Tooltip("MULAI: shown only when the page is the start screen.")] public MenuButtonItem start;

        public event Action StartRequested;
        public bool StartMode { get; private set; }

        bool startWired;

        protected override void Awake()
        {
            base.Awake();
            WireStart();
        }

        public void SetStartMode(bool on)
        {
            WireStart();
            StartMode = on;
            if (start != null) start.gameObject.SetActive(on);
            if (back != null) SetX(back.transform, on ? -StartModeOffset : 0f);
            if (start != null) SetX(start.transform, StartModeOffset);
            if (menu != null) menu.Refresh();
        }

        void WireStart()
        {
            if (startWired || start == null) return;
            startWired = true;
            start.Activated += () => StartRequested?.Invoke();
        }

        static void SetX(Transform t, float x)
        {
            var rt = (RectTransform)t;
            rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
        }
    }
}
