namespace Razef.Player
{
    /// <summary>The sword's three-hit chain (spec 2026-12-11 §3): slash, back-slash, thrust. A click more than
    /// <see cref="Window"/> s after the sword was ready again starts over at hit 1.</summary>
    public class SwordCombo
    {
        public const float Window = 0.6f, FinisherDamage = 1.5f, FinisherKnockback = 3f, FinisherWindup = 0.18f, FinisherHitStop = 1.5f;
        public const int Finisher = 3;
        /// <summary>The finisher thrust plays the thrust clip (<c>Attack02Start</c>).</summary>
        public const int FinisherAnimation = 1;
        /// <summary>Only the sword chains its hits.</summary>
        public const string WeaponId = "sword";

        /// <summary>The last hit thrown (1..3), 0 after a reset.</summary>
        public int Step { get; private set; }

        public int Next(float sinceReady)
        {
            Step = Step <= 0 || Step >= Finisher || sinceReady > Window ? 1 : Step + 1;
            return Step;
        }

        public void Reset() => Step = 0;
    }
}
