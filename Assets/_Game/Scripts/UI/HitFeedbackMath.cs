using UnityEngine;

namespace Razef.UI
{
    /// <summary>Pure math for the player's hit feedback (spec 2026-12-01 §3.1).</summary>
    public static class HitFeedbackMath
    {
        /// <summary>A live indicator within this many degrees takes the new hit instead of another slot.</summary>
        public const float SameDirection = 20f;
        public const float LowHpThreshold = 0.3f;

        /// <summary>Where the hit came from on the ring round the crosshair: degrees clockwise from screen-up, 0 = in front
        /// of the camera, 90 = right, 180 = behind. Flat (height and camera pitch don't matter); null when the source is on
        /// the player.</summary>
        public static float? ScreenAngle(Vector3 player, Vector3 source, float cameraYaw)
        {
            var to = source - player;
            to.y = 0f;
            if (to.sqrMagnitude < 0.01f) return null;
            float world = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg;
            return Mathf.Repeat(world - cameraYaw, 360f);
        }

        /// <summary>Whether a hit gets a direction diamond and a camera shake: not for area damage (fire pool, trap), whose
        /// source is the area's centre; those only flash.</summary>
        public static bool PointsAndShakes(Razef.Combat.DamageInfo info) => !info.FromArea;

        /// <summary>0..1: a fifth of max HP in one hit is the strongest feedback.</summary>
        public static float Intensity(float dealt, float maxHp) => maxHp > 0f ? Mathf.Clamp01(dealt / (maxHp * 0.2f)) : 0f;

        /// <summary>Red edge alpha while HP is below 30 %: pulses at 1 Hz between 0.15 and 0.3; 0 above.</summary>
        public static float LowHpAlpha(float hpFraction, float time)
        {
            if (hpFraction >= LowHpThreshold || hpFraction <= 0f) return 0f;
            return 0.225f + 0.075f * Mathf.Sin(time * 2f * Mathf.PI);
        }

        /// <summary>The indicator slot for a hit at <paramref name="angle"/>: a live slot pointing within
        /// <see cref="SameDirection"/>, else a free one, else the one closest to fading out.</summary>
        public static int SlotFor(float angle, float[] slotAngles, float[] slotLife)
        {
            for (int i = 0; i < slotAngles.Length; i++)
                if (slotLife[i] > 0f && Mathf.Abs(Mathf.DeltaAngle(angle, slotAngles[i])) <= SameDirection) return i;
            int best = 0;
            for (int i = 1; i < slotLife.Length; i++)
                if (slotLife[i] < slotLife[best]) best = i;
            return best;
        }
    }
}
