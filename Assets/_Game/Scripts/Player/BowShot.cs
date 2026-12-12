using UnityEngine;

namespace Razef.Player
{
    /// <summary>The bow's draw (spec 2026-12-11 tarik busur §1, numbers from spec 2026-12-12 ciri khas §1): pressing Attack
    /// starts it, holding fills it in <see cref="DrawTime"/>, releasing shoots. A quick release is the basic shot (the
    /// weapon's own damage, 18), a full draw does <see cref="FullDamage"/> times that (36) at full speed.</summary>
    public class BowShot : HoldCharge
    {
        public const float DrawTime = 0.6f, FullDamage = 2f, MinSpeed = 0.5f;

        public BowShot() : base(DrawTime) { }

        public static float DamageScale(float draw) => Mathf.Lerp(1f, FullDamage, Mathf.Clamp01(draw));
        public static float SpeedScale(float draw) => Mathf.Lerp(MinSpeed, 1f, Mathf.Clamp01(draw));
    }
}
