using System;
using TMPro;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// "JEDA" (spec §5.2): Lanjutkan, Cara Main, Pengaturan, Ulang Run, Menu Utama, Keluar, plus the run status line.
    /// Esc (routed here by <see cref="GameUI"/>) opens it, steps back from a sub-page, and resumes from home. It never
    /// opens over the choice panel or the end screen, and time only resumes when no other modal is open.
    /// </summary>
    public class PauseMenuView : MonoBehaviour
    {
        public const int HomePage = 0, HowToPage = 1, SettingsPage = 2;

        public GameObject root;
        public MenuList homeMenu;
        public PageHost pages;
        public HowToPlayView howTo;
        public SettingsView settings;
        public TMP_Text statusText;

        public MenuButtonItem resumeItem;
        public MenuButtonItem howToItem;
        public MenuButtonItem settingsItem;
        public MenuButtonItem restartItem;
        public MenuButtonItem mainMenuItem;
        public MenuButtonItem quitItem;

        Func<bool> blocked;
        Func<string> status;
        Action onRestart, onMainMenu;
        ModalStack modals;
        UiInput input;
        MenuItemView returnTo;
        bool hooked;

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            Hook();
            root.SetActive(false);
        }

        void OnEnable() => Razef.Localization.Loc.Changed += Relabel;

        void OnDisable() => Razef.Localization.Loc.Changed -= Relabel;

        /// <summary>Re-renders the status line in the current language (labels are LocalizedText).</summary>
        public void Relabel()
        {
            if (IsOpen && statusText != null && status != null) statusText.text = status();
        }

        void Hook()
        {
            if (hooked) return;
            hooked = true;
#if UNITY_WEBGL && !UNITY_EDITOR
            quitItem.gameObject.SetActive(false); // Application.Quit does nothing in a browser
#endif
            resumeItem.Activated += Close;
            howToItem.Activated += () => OpenPage(HowToPage, howToItem);
            settingsItem.Activated += () => OpenPage(SettingsPage, settingsItem);
            restartItem.Activated += () => { Close(); onRestart?.Invoke(); };
            mainMenuItem.Activated += () => onMainMenu?.Invoke();
            quitItem.Activated += Quit;
            howTo.Back += () => pages.Back();
            settings.Back += () => pages.Back();
            pages.PageShown += OnPageShown;
        }

        public void Bind(ModalStack modalStack, Func<bool> isBlocked, Action restart, Action mainMenu, Func<string> statusLine)
        {
            Hook();
            modals = modalStack;
            blocked = isBlocked;
            onRestart = restart;
            onMainMenu = mainMenu;
            status = statusLine;
        }

        /// <summary>Esc: open (unless blocked) → back from a sub-page → close from home.</summary>
        public void HandleEscape()
        {
            if (!IsOpen)
            {
                if (blocked == null || !blocked()) Open();
                return;
            }
            if (pages.Current != HomePage) pages.Back();
            else Close();
        }

        public void Open()
        {
            if (IsOpen) return;
            Hook();
            root.SetActive(true);
            pages.ResetToHome();
            returnTo = null;
            homeMenu.SelectFirst();
            (input ??= new UiInput()).Latch(); // the key the player was walking with must not steer the menu
            if (statusText != null) statusText.text = status != null ? status() : "";
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        public void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            if (modals != null) modals.Close(this);
            else Time.timeScale = 1f;
        }

        void OpenPage(int page, MenuItemView from)
        {
            returnTo = from;
            pages.Open(page);
        }

        void OnPageShown(int page)
        {
            if (page == HomePage) { if (returnTo != null) homeMenu.Select(returnTo); }
            else if (page == HowToPage) howTo.menu.SelectFirst();
            else if (page == SettingsPage) settings.menu.SelectFirst();
        }

        void Update()
        {
            if (!IsOpen || (modals != null && modals.Top != (object)this)) return;
            input ??= new UiInput();
            input.Tick();
            var list = pages.Current == HowToPage ? howTo.menu : pages.Current == SettingsPage ? settings.menu : homeMenu;
            list.Tick(input);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
