using System;
using Razef.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>
    /// Game Over / Victory (spec §5.4): title with a soft glow, a random epitaph, the run table (Level, Waktu, Kill,
    /// Build), the Bare-Hand Run banner, and Coba Lagi / Menu Utama. The red vignette shows only on Game Over.
    /// </summary>
    public class EndScreenView : MonoBehaviour
    {
        public const string GameOverTitle = "GAME OVER";
        public const string VictoryTitle = "VICTORY";

        public UiTheme theme;
        public GameObject root;
        public Image vignette;
        public Image titleGlow;
        public TMP_Text titleText;
        public TMP_Text epitaphText;
        public TMP_Text levelValue;
        public TMP_Text timeValue;
        public TMP_Text killValue;
        public TMP_Text buildValue;
        public GameObject bareHandBanner;
        public MenuList menu;
        public MenuButtonItem retryItem;
        public MenuButtonItem mainMenuItem;

        readonly System.Random rng = new System.Random();
        Action onRetry, onMainMenu;
        ModalStack modals;
        UiInput input;
        bool hooked;

        public bool IsOpen => root.activeSelf;

        public void Bind(ModalStack modalStack) => modals = modalStack;

        bool HasFocus => IsOpen && (modals == null || modals.Top == (object)this);

        void Awake()
        {
            Hook();
            root.SetActive(false);
        }

        void Hook()
        {
            if (hooked) return;
            hooked = true;
            retryItem.Activated += () => onRetry?.Invoke();
            mainMenuItem.Activated += () => onMainMenu?.Invoke();
        }

        public void Show(RunSummary summary, Action retry, Action mainMenu, int levelReached)
        {
            Hook();
            onRetry = retry;
            onMainMenu = mainMenu;

            bool won = summary.Victory;
            titleText.text = won ? VictoryTitle : GameOverTitle;
            titleText.color = won ? theme.victory : theme.danger;
            titleGlow.color = UiTheme.WithAlpha(won ? theme.victory : theme.danger, 0.16f);
            vignette.gameObject.SetActive(!won);
            epitaphText.text = "“" + EndScreenText.Pick(won, rng) + "”";
            bareHandBanner.SetActive(summary.BareHandRun);

            levelValue.text = $"{levelReached} / {GameFlow.FinalLevel}";
            timeValue.text = RunText.Clock(summary.PlayTime);
            killValue.text = summary.Kills.ToString();
            buildValue.text = RunText.Build(summary.WeaponName, summary.BuffNames);

            root.SetActive(true);
            menu.SelectFirst();
            (input ??= new UiInput()).Latch();
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        void Update()
        {
            if (!HasFocus) return;
            input ??= new UiInput();
            input.Tick();
            menu.Tick(input);
        }
    }
}
