using NUnit.Framework;
using Razef.Player;
using Razef.Stats;

namespace Razef.Tests
{
    /// <summary>FP aim mode (hold right click): only ranged weapons zoom over the shoulder, and never for a dead player.</summary>
    public class AimModeTests
    {
        [TestCase(AttackType.Projectile, true)]
        [TestCase(AttackType.MagicProjectile, true)]
        [TestCase(AttackType.MeleeArc, false)]
        [TestCase(AttackType.Pierce, false)]
        [TestCase(AttackType.Radial, false)]
        public void OnlyRangedWeaponsAim(AttackType type, bool aims) =>
            Assert.AreEqual(aims, PlayerCombat.CanAim(aimHeld: true, type, dead: false));

        [Test]
        public void NotHeld_DoesNotAim() => Assert.IsFalse(PlayerCombat.CanAim(false, AttackType.Projectile, false));

        [Test]
        public void Dead_DoesNotAim() => Assert.IsFalse(PlayerCombat.CanAim(true, AttackType.Projectile, true));
    }
}
