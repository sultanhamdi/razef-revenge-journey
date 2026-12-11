using UnityEngine;

namespace Razef.Player
{
    /// <summary>The weapon swap's feel (spec 2026-12-11 §4): the new weapon grows in to <see cref="Peak"/> by
    /// <see cref="GrowTime"/> and settles at 1 by <see cref="Duration"/>; the HUD's weapon lines flash and fade.</summary>
    public static class SwapPop
    {
        public const float Duration = 0.3f, GrowTime = 0.18f, Peak = 1.1f;

        public static float Scale(float t)
        {
            if (t <= 0f) return 0f;
            if (t >= Duration) return 1f;
            if (t <= GrowTime)
            {
                float u = t / GrowTime;
                return Peak * (1f - (1f - u) * (1f - u)); // ease out
            }
            return Mathf.Lerp(Peak, 1f, Mathf.SmoothStep(0f, 1f, (t - GrowTime) / (Duration - GrowTime)));
        }

        /// <summary>The weapon mount's scale <paramref name="t"/> s into a swap: its rest scale times <see cref="Scale"/>.</summary>
        public static Vector3 MountScale(Vector3 rest, float t) => t >= Duration ? rest : rest * Scale(t);

        public static float Flash(float t) => t < 0f || t >= Duration ? 0f : 1f - t / Duration;
    }
}
