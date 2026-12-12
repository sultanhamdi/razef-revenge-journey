namespace Razef.AI
{
    /// <summary>An enemy knocked off balance (spec 2026-12-12 ciri khas §5): it can't act for a moment, then can't be
    /// staggered again for <see cref="Immunity"/> s, so a flurry never locks it in place.</summary>
    public class Stagger
    {
        public const float Immunity = 2f;

        float until = float.NegativeInfinity, immuneUntil = float.NegativeInfinity;

        public bool IsActive(float now) => now < until;

        public bool TryStart(float now, float seconds)
        {
            if (seconds <= 0f || now < immuneUntil) return false;
            until = now + seconds;
            immuneUntil = until + Immunity;
            return true;
        }
    }
}
