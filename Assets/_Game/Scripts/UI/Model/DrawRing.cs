using UnityEngine;

namespace Razef.UI
{
    /// <summary>The bow's draw ring around the crosshair (spec 2026-12-11 §1.2): it fills with the draw, and the moment
    /// the string is fully drawn it pops to <see cref="PopScale"/> and settles back over <see cref="PopTime"/>, bright.</summary>
    public static class DrawRing
    {
        public const float PopScale = 1.3f, PopTime = 0.15f;

        public static float Fill(float draw) => Mathf.Clamp01(draw);

        /// <param name="sinceFull">Seconds since the draw became full; negative while it isn't.</param>
        public static float Scale(float sinceFull) =>
            sinceFull < 0f || sinceFull >= PopTime ? 1f : Mathf.Lerp(PopScale, 1f, sinceFull / PopTime);

        /// <summary>Full, allowing for the per-frame float sum (30 × 0.02 s / 0.6 s = 0.9999992).</summary>
        public static bool IsFull(float draw) => draw >= 1f - FullTolerance;

        const float FullTolerance = 1e-3f;
    }
}
