using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// Main menu scene (spec §5.1): home list (Mulai, Cara Main, Pengaturan, Kredit, Keluar) over the alchemist
    /// silhouette, plus the shared pages. Esc on a page goes back home. Mulai shows Cara Main first as a start screen;
    /// its MULAI fades to black and loads the game.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        public const float StartFadeDuration = 0.25f;
        public const int HomePage = 0, HowToPage = 1, SettingsPage = 2, CreditsPage = 3;

        public UiTheme theme;
        public MenuList homeMenu;
        public PageHost pages;
        public HowToPlayView howTo;
        public SettingsView settings;
        public CreditsView credits;
        [Tooltip("Full-screen ink overlay faded in before the game loads.")] public CanvasGroup fade;
        [Tooltip("Bottom-left \"v<version>\".")] public TMPro.TMP_Text footer;

        public MenuButtonItem startItem;
        public MenuButtonItem howToItem;
        public MenuButtonItem settingsItem;
        public MenuButtonItem creditsItem;
        public MenuButtonItem quitItem;

        UiInput input;
        GameSettings gameSettings;
        MenuItemView returnTo;
        float fadeTime = -1f;

        public bool IsStarting => fadeTime >= 0f;

        void Awake()
        {
            input = new UiInput();
            input.Latch();
            CursorLock.Apply(true); // coming back from a game leaves it locked
            gameSettings = SettingsApplier.LoadSaved();
            SettingsApplier.Apply(gameSettings);
            settings.Bind(gameSettings);
            var lib = Razef.Audio.GameAudio.Library;
            if (lib != null) Razef.Audio.GameAudio.PlayMusic(lib.menuMusic, lib.menuMusicVolume);

#if UNITY_WEBGL && !UNITY_EDITOR
            quitItem.gameObject.SetActive(false);
#endif
            startItem.Activated += OpenStart;
            howToItem.Activated += () =>
            {
                howTo.SetStartMode(false);
                OpenPage(HowToPage, howToItem);
            };
            howTo.StartRequested += StartGame;
            settingsItem.Activated += () => OpenPage(SettingsPage, settingsItem);
            creditsItem.Activated += () => OpenPage(CreditsPage, creditsItem);
            quitItem.Activated += Application.Quit;
            howTo.Back += Back;
            settings.Back += Back;
            credits.Back += Back;
            pages.PageShown += OnPageShown;

            pages.ResetToHome();
            fade.alpha = 0f;
            fade.blocksRaycasts = false;
        }

        void Update()
        {
            if (IsStarting)
            {
                fadeTime += Time.unscaledDeltaTime;
                fade.alpha = Mathf.Clamp01(fadeTime / StartFadeDuration);
                if (fadeTime >= StartFadeDuration)
                {
                    fadeTime = -1f;
                    SceneFlow.LoadGame();
                }
                return;
            }

            input.Tick();
            if (pages.Current == HomePage)
            {
                homeMenu.Tick(input);
                return;
            }
            var page = PageView(pages.Current);
            if (page != null) page.menu.Tick(input);
            if (input.CancelPressed) Back();
        }

        /// <summary>Mulai: Cara Main with MULAI selected, so Enter (or A) starts the run.</summary>
        public void OpenStart()
        {
            if (IsStarting) return;
            howTo.SetStartMode(true);
            OpenPage(HowToPage, startItem);
        }

        public void StartGame()
        {
            if (IsStarting) return;
            fadeTime = 0f;
            fade.blocksRaycasts = true;
        }

        public void OpenPage(int page, MenuItemView from)
        {
            if (IsStarting) return;
            returnTo = from;
            pages.Open(page);
        }

        public void Back() => pages.Back();

        MenuPageView PageView(int page) =>
            page == HowToPage ? howTo : page == SettingsPage ? settings : page == CreditsPage ? (MenuPageView)credits : null;

        void OnPageShown(int page)
        {
            if (page == HomePage)
            {
                if (returnTo != null) homeMenu.Select(returnTo);
                return;
            }
            if (page == HowToPage && howTo.StartMode)
            {
                howTo.menu.Select(howTo.start);
                return;
            }
            var view = PageView(page);
            if (view != null) view.menu.SelectFirst();
        }
    }
}
