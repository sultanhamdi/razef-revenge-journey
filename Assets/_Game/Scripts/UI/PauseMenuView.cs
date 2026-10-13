using System;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Esc menu: Lanjut / Ulang / Keluar. Never opens over the choice panel or the end screen, and closing it
    /// only resumes time when no other modal is open (see <see cref="ModalStack"/>).</summary>
    public class PauseMenuView : MonoBehaviour
    {
        public GameObject root;
        public Button resumeButton;
        public Button restartButton;
        public Button quitButton;

        Func<bool> blocked;
        Action onRestart;
        ModalStack modals;

        public bool IsOpen => root.activeSelf;

        void Awake()
        {
            resumeButton.onClick.AddListener(Close);
            restartButton.onClick.AddListener(() => { Close(); onRestart?.Invoke(); });
            quitButton.onClick.AddListener(Quit);
#if UNITY_WEBGL && !UNITY_EDITOR
            quitButton.gameObject.SetActive(false); // Application.Quit does nothing in a browser
#endif
            root.SetActive(false);
        }

        public void Bind(ModalStack modalStack, Func<bool> isBlocked, Action restart)
        {
            modals = modalStack;
            blocked = isBlocked;
            onRestart = restart;
        }

        public void Toggle()
        {
            if (IsOpen) { Close(); return; }
            if (blocked != null && blocked()) return;
            root.SetActive(true);
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }

        void Close()
        {
            if (!IsOpen) return;
            root.SetActive(false);
            if (modals != null) modals.Close(this);
            else Time.timeScale = 1f;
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
