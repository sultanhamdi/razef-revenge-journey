using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §1: hold to draw the bow (full in 0.6 s), release to shoot; a full draw is the GDD shot.</summary>
    public class BowShotTests
    {
        [TestCase(0f, 0.2f, 0.5f)]
        [TestCase(0.5f, 0.6f, 0.75f)]
        [TestCase(1f, 1f, 1f)]
        [TestCase(2f, 1f, 1f)]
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

        /// <summary>Spamming clicks must be worse than drawing in full (§1: 13.3 vs 8 DPS at the bow's 0.3 s cooldown).</summary>
        [Test]
        public void FullDraw_BeatsSpamming()
        {
            const float damage = 12f, cooldown = 0.3f;
            float full = damage / (BowShot.DrawTime + cooldown);
            float spam = damage * BowShot.DamageScale(0f) / cooldown;
            Assert.AreEqual(13.33f, full, 0.01f);
            Assert.AreEqual(8f, spam, 1e-3f);
            Assert.Greater(full, spam);
        }
    }
}
