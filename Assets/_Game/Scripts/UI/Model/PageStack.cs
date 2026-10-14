using System;
using System.Collections.Generic;

namespace Razef.UI
{
    /// <summary>Menu pages over a fixed root (e.g. Pause → Pengaturan). Esc pops; the root never pops.</summary>
    public class PageStack<T>
    {
        readonly List<T> pages = new List<T>();

        /// <summary>(from, to) after every change.</summary>
        public event Action<T, T> Changed;

        public PageStack(T root) => pages.Add(root);

        public T Top => pages[pages.Count - 1];
        public int Depth => pages.Count;

        public void Push(T page)
        {
            var from = Top;
            pages.Add(page);
            Changed?.Invoke(from, page);
        }

        public bool Pop()
        {
            if (pages.Count <= 1) return false;
            var from = Top;
            pages.RemoveAt(pages.Count - 1);
            Changed?.Invoke(from, Top);
            return true;
        }

        public void Reset()
        {
            if (pages.Count <= 1) return;
            var from = Top;
            pages.RemoveRange(1, pages.Count - 1);
            Changed?.Invoke(from, Top);
        }
    }
}
