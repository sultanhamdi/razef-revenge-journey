using System;

namespace Razef.UI
{
    /// <summary>Keyboard cursor over a list of rows: wraps around and skips rows that are hidden or disabled.
    /// <see cref="Index"/> is −1 while nothing is selected.</summary>
    public class MenuCursor
    {
        readonly int count;
        readonly Func<int, bool> isAvailable;

        public int Index { get; private set; } = -1;

        public MenuCursor(int count, Func<int, bool> isAvailable)
        {
            this.count = count;
            this.isAvailable = isAvailable ?? (_ => true);
        }

        /// <summary>Selects the first available row (or −1) and returns it.</summary>
        public int First()
        {
            Index = Scan(-1, +1);
            return Index;
        }

        /// <summary>Steps by the sign of <paramref name="delta"/>, wrapping and skipping unavailable rows.</summary>
        public int Move(int delta)
        {
            if (delta == 0) return Index;
            int dir = delta > 0 ? 1 : -1;
            int from = Index >= 0 ? Index : (dir > 0 ? -1 : count);
            Index = Scan(from, dir);
            return Index;
        }

        public void Set(int i)
        {
            if (i >= 0 && i < count && isAvailable(i)) Index = i;
        }

        int Scan(int from, int dir)
        {
            for (int step = 1; step <= count; step++)
            {
                int i = ((from + dir * step) % count + count) % count;
                if (isAvailable(i)) return i;
            }
            return -1;
        }
    }

    public static class OptionCycle
    {
        /// <summary>Wrapping step through <paramref name="count"/> options (stepper rows).</summary>
        public static int Step(int index, int count, int delta)
        {
            if (count <= 0) return 0;
            return ((index + delta) % count + count) % count;
        }
    }
}
