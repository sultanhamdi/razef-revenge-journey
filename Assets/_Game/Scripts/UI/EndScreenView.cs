using System;
using Razef.Core;
using Razef.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>
    /// End of run (spec §5.4, Victory per spec 2026-10-17 §5). Game Over: red vignette, title, epitaph, the run table
    /// and Coba Lagi / Menu Utama. Victory: the "Fajar Emas" layout driven by <see cref="VictoryReveal"/>; Enter or a
    /// click during its reveal only skips it.
    /// </summary>
    public class EndScreenView : MonoBehaviour
    {
        public const string GameOverTitle = "GAME OVER";
        public const string VictoryTitle = "VICTORY";

        public UiTheme theme;
        public GameObject root;

        [Header("Game Over")]
        public GameObject gameOverLayout;
        public Image vignette;
        public Image titleGlow;
        public TMP_Text titleText;
        public TMP_Text epitaphText;
        public TMP_Text levelValue;
        public TMP_Text timeValue;
        public TMP_Text killValue;
        public TMP_Text buildValue;
        public MenuList menu;
        public MenuButtonItem retryItem;
        public MenuButtonItem mainMenuItem;

        [Header("Victory")]
        public VictoryReveal victory;
        public Image vignetteGold;
        public TMP_Text victoryEpitaph;
        public TMP_Text victoryLevel;
        public TMP_Text victoryBuild;
        [Tooltip("\"Razef Bare-Hand Run!\" (Victory only)")] public GameObject bareHandBanner;

        readonly System.Random rng = new System.Random();
        Action onRetry, onMainMenu;
        ModalStack modals;
        UiInput input;
        bool hooked, won;
        string epitaphKey;

        public bool IsOpen => root.activeSelf;

        /// <summary>The button row the player is using: the Victory one or the Game Over one.</summary>
        public MenuList ActiveMenu => won ? victory.menu : menu;

        public void Bind(ModalStack modalStack) => modals = modalStack;

        bool HasFocus => IsOpen && (modals == null || modals.Top == (object)this);

        void Awake()
        {
            Hook();
            root.SetActive(false);
        }

        void OnEnable() => Loc.Changed += Relabel;

        void OnDisable() => Loc.Changed -= Relabel;

        /// <summary>Re-renders the epitaph in the current language (labels are LocalizedText).</summary>
        public void Relabel()
        {
            if (!IsOpen || epitaphKey == null) return;
            (won ? victoryEpitaph : epitaphText).text = Quote(Loc.T(epitaphKey));
        }

        static string Quote(string s) => "“" + s + "”";

        void Hook()
        {
            if (hooked) return;
            hooked = true;
            retryItem.Activated += () => onRetry?.Invoke();
            mainMenuItem.Activated += () => onMainMenu?.Invoke();
            victory.retryItem.Activated += () => onRetry?.Invoke();
            victory.mainMenuItem.Activated += () => onMainMenu?.Invoke();
        }

        public void Show(RunSummary summary, Action retry, Action mainMenu, int levelReached)
        {
            Hook();
            onRetry = retry;
            onMainMenu = mainMenu;
            won = summary.Victory;
            epitaphKey = EndScreenText.PickKey(won, rng);
            string level = $"{levelReached} / {GameFlow.FinalLevel}";
            string build = RunText.Build(summary.WeaponName, summary.BuffNames);

            gameOverLayout.SetActive(!won);
            victory.gameObject.SetActive(won);
            root.SetActive(true);

            if (won)
            {
                victoryEpitaph.text = Quote(Loc.T(epitaphKey));
                victoryLevel.text = level;
                victoryBuild.text = build;
                bareHandBanner.SetActive(summary.BareHandRun);
                victory.Play(summary.PlayTime, summary.Kills);
            }
            else
            {
                titleText.text = GameOverTitle;
                titleText.color = theme.danger;
                titleGlow.color = UiTheme.WithAlpha(theme.danger, 0.16f);
                epitaphText.text = Quote(Loc.T(epitaphKey));
                levelValue.text = level;
                timeValue.text = RunText.Clock(summary.PlayTime);
                killValue.text = summary.Kills.ToString();
                buildValue.text = build;
                menu.SelectFirst();
            }

            // Latching also swallows a Submit already held (e.g. Enter from the last attack), so it can't skip.
            (input ??= new UiInput()).Latch();
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        void Update()
        {
            if (!HasFocus) return;
            input ??= new UiInput();
            input.Tick();
            if (won && !victory.Done)
            {
                if (input.SubmitPressed || input.ClickPressed) victory.Skip();
                return; // the skip press never reaches the buttons
            }
            ActiveMenu.Tick(input);
        }
    }
}
