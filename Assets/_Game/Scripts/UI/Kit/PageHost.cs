using System;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// Pages of one menu (index 0 = home) over a <see cref="PageStack{T}"/>. The top page fades in and the previous
    /// one fades out (0.15 s, unscaled); only the top page takes input.
    /// </summary>
    public class PageHost : MonoBehaviour
    {
        public CanvasGroup[] pages;
        public float fadeDuration = 0.15f;

        PageStack<int> stack;

        public PageStack<int> Stack
        {
            get
            {
                if (stack == null)
                {
                    stack = new PageStack<int>(0);
                    stack.Changed += OnChanged;
                }
                return stack;
            }
        }

        public int Current => Stack.Top;

        /// <summary>The page that just became the top one.</summary>
        public event Action<int> PageShown;

        void OnEnable()
        {
            if (pages == null) return;
            for (int i = 0; i < pages.Length; i++) SetInteractive(i, i == Current);
        }

        public void Open(int page)
        {
            if (page <= 0 || pages == null || page >= pages.Length || page == Current) return;
            Stack.Push(page);
        }

        /// <summary>Pops one page; false (and nothing happens) on the home page.</summary>
        public bool Back() => Stack.Pop();

        /// <summary>Home page, no fade (used when the menu opens).</summary>
        public void ResetToHome()
        {
            Stack.Reset();
            if (pages == null) return;
            for (int i = 0; i < pages.Length; i++)
            {
                if (pages[i] == null) continue;
                bool home = i == 0;
                pages[i].alpha = home ? 1f : 0f;
                pages[i].gameObject.SetActive(home);
                SetInteractive(i, home);
            }
        }

        void OnChanged(int from, int to)
        {
            if (pages == null) return;
            for (int i = 0; i < pages.Length; i++) SetInteractive(i, i == to);
            if (to >= 0 && to < pages.Length && pages[to] != null) pages[to].gameObject.SetActive(true);
            PageShown?.Invoke(to);
        }

        void Update()
        {
            if (pages == null) return;
            float step = fadeDuration > 0f ? Time.unscaledDeltaTime / fadeDuration : 1f;
            for (int i = 0; i < pages.Length; i++)
            {
                var page = pages[i];
                if (page == null || !page.gameObject.activeSelf) continue;
                float target = i == Current ? 1f : 0f;
                page.alpha = Mathf.MoveTowards(page.alpha, target, step);
                if (target == 0f && page.alpha <= 0f) page.gameObject.SetActive(false);
            }
        }

        void SetInteractive(int i, bool on)
        {
            if (pages[i] == null) return;
            pages[i].interactable = on;
            pages[i].blocksRaycasts = on;
        }
    }
}
