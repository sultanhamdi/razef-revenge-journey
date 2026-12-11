using NUnit.Framework;
using Razef.Combat;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §2: a blocked hit costs 1.5× its raw damage; stamina comes back 25/s after 1 s without
    /// a blocked hit and never while blocking; a hit the stamina can't pay for breaks the guard for 1.5 s.</summary>
    public class StaminaTests
    {
        [Test]
        public void StartsFull() => Assert.AreEqual(100f, new Stamina().Current, 1e-4f);

        [Test]
        public void BlockedHit_CostsOneAndAHalfTimesItsDamage()
        {
            var s = new Stamina();
            Assert.IsTrue(s.TrySpend(15f));
            Assert.AreEqual(77.5f, s.Current, 1e-4f);
        }

        [Test]
        public void Regen_WaitsOneSecond_Then25PerSecond()
        {
            var s = new Stamina();
            s.TrySpend(20f); // 70
            s.Tick(0.9f, blocking: false);
            Assert.AreEqual(70f, s.Current, 1e-4f, "still in the delay");
            s.Tick(0.1f, blocking: false);
            s.Tick(0.4f, blocking: false);
            Assert.AreEqual(80f, s.Current, 1e-3f);
            s.Tick(5f, blocking: false);
            Assert.AreEqual(100f, s.Current, 1e-4f, "capped");
        }

        [Test]
        public void NoRegen_WhileBlocking()
        {
            var s = new Stamina();
            s.TrySpend(20f);
            s.Tick(3f, blocking: true);
            Assert.AreEqual(70f, s.Current, 1e-4f);
        }

        [Test]
        public void HitItCantPayFor_BreaksTheGuard()
        {
            var s = new Stamina();
            s.TrySpend(33.4f); // 49.9 left
            Assert.IsFalse(s.TrySpend(40f), "60 > 49.9");
            Assert.AreEqual(0f, s.Current, 1e-4f);
            Assert.IsTrue(s.Broken);
            s.Tick(1.49f, blocking: false);
            Assert.IsTrue(s.Broken);
            s.Tick(0.02f, blocking: false);
            Assert.IsFalse(s.Broken);
        }

        /// <summary>The HUD bar shows while blocking or refilling, lingers 1 s once full, then fades.</summary>
        [Test]
        public void HudBar_ShowsWhileUsed_AndLingers()
        {
            Assert.IsTrue(Razef.UI.HUDView.ShowStamina(true, 1f, 5f), "blocking");
            Assert.IsTrue(Razef.UI.HUDView.ShowStamina(false, 0.5f, 0f), "refilling");
            Assert.IsTrue(Razef.UI.HUDView.ShowStamina(false, 1f, 0.5f), "just full");
            Assert.IsFalse(Razef.UI.HUDView.ShowStamina(false, 1f, 1.1f), "full a while");
        }

        [Test]
        public void Refill_FillsAndMends()
        {
            var s = new Stamina();
            s.TrySpend(200f);
            s.Refill();
            Assert.AreEqual(100f, s.Current, 1e-4f);
            Assert.IsFalse(s.Broken);
        }
    }
}
