using UnityEngine;

namespace Razef.Player
{
    /// <summary>The hammer's charge (spec 2026-12-12 ciri khas §2): a tap is the GDD slam, holding Attack makes it stronger
    /// up to <see cref="FullTime"/>. The slam's own windup still runs after the release.</summary>
    public class HammerCharge : HoldCharge
    {
        public const string WeaponId = "hammer";
        public const float FullTime = 0.8f, FullDamage = 1.6f, FullArea = 1.3f, FullKnockback = 1.5f, FullWeight = 1.5f;

        public HammerCharge() : base(FullTime) { }

        /// <summary>The slam after a charge of <paramref name="charge"/> (0..1). The extra knockback is a share of the
        /// weapon's own, so Lightweight Alloy keeps it at 0.</summary>
        public static AttackPlan Plan(AttackPlan slam, float charge, float knockback)
        {
            charge = Mathf.Clamp01(charge);
            slam.Charged = true;
            slam.DamageScale = Mathf.Lerp(1f, FullDamage, charge);
            slam.AreaScale = Mathf.Lerp(1f, FullArea, charge);
            slam.KnockbackAdd = knockback * Mathf.Lerp(0f, FullKnockback - 1f, charge);
            slam.HitStopScale = Mathf.Lerp(1f, FullWeight, charge);
            return slam;
        }
    }
}
