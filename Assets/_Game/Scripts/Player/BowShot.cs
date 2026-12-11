using UnityEngine;

namespace Razef.Player
{
    /// <summary>The bow's draw (spec 2026-12-11 tarik busur §1): pressing Attack starts it, holding fills it in
    /// <see cref="DrawTime"/>, releasing shoots. A full draw is the GDD shot (12 damage, 35 m/s); a quick release keeps
    /// <see cref="MinDamage"/> of the damage and <see cref="MinSpeed"/> of the speed.</summary>
    public class BowShot
    {
        public const float DrawTime = 0.6f, MinDamage = 0.2f, MinSpeed = 0.5f;

        public static float DamageScale(float draw) => Mathf.Lerp(MinDamage, 1f, Mathf.Clamp01(draw));
        public static float SpeedScale(float draw) => Mathf.Lerp(MinSpeed, 1f, Mathf.Clamp01(draw));

        public bool Drawing { get; private set; }
        /// <summary>0..1 while drawing, 0 otherwise.</summary>
        public float Draw { get; private set; }

        public void Begin()
        {
            Drawing = true;
            Draw = 0f;
        }

        public void Tick(float dt)
        {
            if (Drawing) Draw = Mathf.Min(1f, Draw + Mathf.Max(0f, dt) / DrawTime);
        }

        /// <summary>Lets the arrow go: returns how far the string was drawn.</summary>
        public float Release()
        {
            float draw = Draw;
            Drawing = false;
            Draw = 0f;
            return draw;
        }

        /// <summary>Drops the draw without a shot (dodge, swap, death, pause); true if there was one.</summary>
        public bool Cancel()
        {
            if (!Drawing) return false;
            Drawing = false;
            Draw = 0f;
            return true;
        }
    }
}
