using NUnit.Framework;
using Razef.Combat;
using Razef.Player;
using Razef.Stats;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §2: melee weapons block hits from within 60° of the facing; area hits and backstabs
    /// always land.</summary>
    public class BlockMathTests
    {
        static Vector3 At(float degrees) => Quaternion.Euler(0f, degrees, 0f) * Vector3.forward * 3f;

        [TestCase(0f, true)]
        [TestCase(59f, true)]
        [TestCase(-59f, true)]
        [TestCase(61f, false)]
        [TestCase(180f, false)]
        public void InFront_Within60Degrees(float degrees, bool front) =>
            Assert.AreEqual(front, BlockMath.InFront(Vector3.zero, Vector3.forward, At(degrees)));

        [Test]
        public void SourceOnTopOfThePlayer_CountsAsFront() =>
            Assert.IsTrue(BlockMath.InFront(Vector3.zero, Vector3.forward, Vector3.up));

        [Test]
        public void AreaAndBackstab_AreNotBlockable()
        {
            Assert.IsTrue(BlockMath.Blockable(new DamageInfo { Amount = 10f }));
            Assert.IsFalse(BlockMath.Blockable(new DamageInfo { Amount = 10f, FromArea = true }));
            Assert.IsFalse(BlockMath.Blockable(new DamageInfo { Amount = 10f, IsBackstab = true }));
        }

        [TestCase(AttackType.MeleeArc, true)]
        [TestCase(AttackType.Pierce, true)]
        [TestCase(AttackType.Radial, true)]
        [TestCase(AttackType.Projectile, false)]
        [TestCase(AttackType.MagicProjectile, false)]
        public void OnlyMeleeWeaponsBlock(AttackType type, bool blocks) =>
            Assert.AreEqual(blocks, PlayerBlock.CanBlock(true, type, false, false, false, false));

        [Test]
        public void NoBlock_WhenNotHeld_Dead_Dodging_MidSwing_OrBroken()
        {
            Assert.IsFalse(PlayerBlock.CanBlock(false, AttackType.MeleeArc, false, false, false, false), "not held");
            Assert.IsFalse(PlayerBlock.CanBlock(true, AttackType.MeleeArc, true, false, false, false), "dead");
            Assert.IsFalse(PlayerBlock.CanBlock(true, AttackType.MeleeArc, false, true, false, false), "dodging");
            Assert.IsFalse(PlayerBlock.CanBlock(true, AttackType.MeleeArc, false, false, true, false), "windup");
            Assert.IsFalse(PlayerBlock.CanBlock(true, AttackType.MeleeArc, false, false, false, true), "guard broken");
        }

        [Test]
        public void BlockedHit_Keeps30Percent() => Assert.AreEqual(0.3f, BlockMath.DamageKept, 1e-4f);
    }
}
