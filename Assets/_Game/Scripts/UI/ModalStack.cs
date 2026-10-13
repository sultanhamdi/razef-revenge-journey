using System;
using System.Collections.Generic;

namespace Razef.UI
{
    /// <summary>Single owner of "the game is paused by a UI": every modal (pause menu, choice panel, end screen) opens and
    /// closes through it, and time only resumes when the last one closes (review finding I1).</summary>
    public sealed class ModalStack
    {
        readonly List<object> open = new List<object>();

        public bool AnyOpen => open.Count > 0;
        public object Top => open.Count > 0 ? open[open.Count - 1] : null;

        /// <summary>true when the first modal opens, false when the last one closes.</summary>
        public event Action<bool> PausedChanged;

        public bool IsOpen(object owner) => open.Contains(owner);

        public void Open(object owner)
        {
            if (open.Contains(owner)) return;
            open.Add(owner);
            if (open.Count == 1) PausedChanged?.Invoke(true);
        }

        public void Close(object owner)
        {
            if (!open.Remove(owner)) return;
            if (open.Count == 0) PausedChanged?.Invoke(false);
        }
    }
}
