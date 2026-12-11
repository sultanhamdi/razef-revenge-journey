using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §3: slash, back-slash, thrust; the next click must come within 0.6 s of the sword
    /// being ready again, else the chain starts over.</summary>
    public class SwordComboTests
    {
        [Test]
        public void Cycles_1_2_3_1_WithinTheWindow()
        {
            var c = new SwordCombo();
            Assert.AreEqual(1, c.Next(0f));
            Assert.AreEqual(2, c.Next(0.1f));
            Assert.AreEqual(3, c.Next(0.59f));
            Assert.AreEqual(1, c.Next(0f));
        }

        [Test]
        public void LateClick_StartsOver()
        {
            var c = new SwordCombo();
            c.Next(0f);
            Assert.AreEqual(1, c.Next(0.61f));
            Assert.AreEqual(2, c.Next(0.2f));
        }

        [Test]
        public void Reset_StartsOver()
        {
            var c = new SwordCombo();
            c.Next(0f);
            c.Next(0f);
            c.Reset();
            Assert.AreEqual(0, c.Step);
            Assert.AreEqual(1, c.Next(0f));
        }

        [Test]
        public void Finisher_Numbers()
        {
            Assert.AreEqual(1.5f, SwordCombo.FinisherDamage, 1e-4f);
            Assert.AreEqual(3f, SwordCombo.FinisherKnockback, 1e-4f);
            Assert.AreEqual(0.18f, SwordCombo.FinisherWindup, 1e-4f);
        }
    }
}
