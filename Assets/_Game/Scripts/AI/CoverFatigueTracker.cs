namespace Razef.AI
{
    /// <summary>Makes a Shooter "peek": after <c>safeDuration</c> continuously in cover its TakeCover score is
    /// reduced until <c>peekDuration</c> after it last left cover (design doc §7.3).</summary>
    public sealed class CoverFatigueTracker
    {
        readonly float safeDuration;
        readonly float peekDuration;
        bool inCover;
        bool stintFatigued;
        float stintStart;
        float lastInCover;
        float fatiguedUntil = float.NegativeInfinity;

        public bool Fatigued { get; private set; }

        public CoverFatigueTracker(float safeDuration, float peekDuration)
        {
            this.safeDuration = safeDuration;
            this.peekDuration = peekDuration;
        }

        public void Update(bool nowInCover, float now)
        {
            if (nowInCover)
            {
                if (!inCover) { stintStart = now; stintFatigued = false; }
                if (now - stintStart >= safeDuration - 1e-4f) stintFatigued = true;
                lastInCover = now;
            }
            else if (inCover)
            {
                if (stintFatigued) fatiguedUntil = lastInCover + peekDuration;
                stintFatigued = false;
            }

            inCover = nowInCover;
            Fatigued = stintFatigued || now <= fatiguedUntil;
        }
    }
}
