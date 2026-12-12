using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §1: hold to draw the bow (full in 0.6 s), release to shoot. Spec 2026-12-12 ciri khas §1:
    /// a tap does 18, a full draw 36.</summary>
    public class BowShotTests
    {
        [TestCase(0f, 1f, 0.5f)]
        [TestCase(0.5f, 1.5f, 0.75f)]
        [TestCase(1f, 2f, 1f)]
        [TestCase(2f, 2f, 1f)]
        public void Scales_FollowTheDraw(float draw, float damage, float speed)
        {
            Assert.AreEqual(damage, BowShot.DamageScale(draw), 1e-4f, "damage");
            Assert.AreEqual(speed, BowShot.SpeedScale(draw), 1e-4f, "speed");
        }

        [Test]
        public void Draw_FillsInDrawTime_ThenHolds()
        {
            var bow = new BowShot();
            bow.Begin();
            Assert.IsTrue(bow.Drawing);
            bow.Tick(0.3f);
            Assert.AreEqual(0.5f, bow.Draw, 1e-4f);
            bow.Tick(1f);
            Assert.AreEqual(1f, bow.Draw, 1e-4f);
        }

        [Test]
        public void Release_ReturnsTheDraw_AndStops()
        {
            var bow = new BowShot();
            bow.Begin();
            bow.Tick(0.15f);
            Assert.AreEqual(0.25f, bow.Release(), 1e-4f);
            Assert.IsFalse(bow.Drawing);
            Assert.AreEqual(0f, bow.Draw, 1e-4f);
        }

        [Test]
        public void Cancel_OnlyOncePerDraw()
        {
            var bow = new BowShot();
            Assert.IsFalse(bow.Cancel(), "nothing drawn");
            bow.Begin();
            bow.Tick(0.2f);
            Assert.IsTrue(bow.Cancel());
            Assert.IsFalse(bow.Cancel());
            Assert.IsFalse(bow.Drawing);
            Assert.AreEqual(0f, bow.Draw, 1e-4f);
        }

        [Test]
        public void Tick_DoesNothingWhenNotDrawing()
        {
            var bow = new BowShot();
            bow.Tick(1f);
            Assert.AreEqual(0f, bow.Draw, 1e-4f);
        }

        /// <summary>18 for a tap, 36 for a full draw, and neither out-damages the other over time (30 DPS both).</summary>
        [Test]
        public void TapAndFullDraw_AreWorthTheSame()
        {
            var bow = TestData.Compute(TestData.LoadWeapon("bow"));
            float tap = bow.Damage * BowShot.DamageScale(0f), full = bow.Damage * BowShot.DamageScale(1f);
            Assert.AreEqual((18f, 36f), (tap, full));
            Assert.AreEqual(30f, tap / bow.AttackCooldown, 1e-3f);
            Assert.AreEqual(30f, full / (BowShot.DrawTime + bow.AttackCooldown), 1e-3f);
        }
    }
}
