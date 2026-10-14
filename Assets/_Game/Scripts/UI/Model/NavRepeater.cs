namespace Razef.UI
{
    /// <summary>Turns a held navigation direction (−1, 0, +1) into presses: once on press, then after
    /// <see cref="Delay"/> every <see cref="Interval"/> seconds while held.</summary>
    public class NavRepeater
    {
        public const float Delay = 0.35f, Interval = 0.12f;

        int held;
        float next;
        bool latched;

        public int Step(int dir, float now)
        {
            if (dir == 0) { held = 0; latched = false; return 0; }
            if (dir != held) { held = dir; latched = false; next = now + Delay; return dir; }
            if (latched || now < next) return 0;
            next = now + Interval;
            return dir;
        }

        /// <summary>Treats <paramref name="dir"/> as already held, with no repeat, until it is released: a menu that
        /// opens while the player is still walking (WASD = Navigate) must not start scrolling.</summary>
        public void Latch(int dir)
        {
            held = dir;
            latched = dir != 0;
        }
    }
}
