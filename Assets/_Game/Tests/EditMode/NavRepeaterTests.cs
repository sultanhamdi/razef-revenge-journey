using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class NavRepeaterTests
    {
        [Test]
        public void Press_FiresOnce_ThenRepeatsAfterDelay()
        {
            var r = new NavRepeater();
            Assert.AreEqual(1, r.Step(1, 0f));
            Assert.AreEqual(0, r.Step(1, 0.1f));
            Assert.AreEqual(1, r.Step(1, 0.36f), "first repeat after 0.35 s");
            Assert.AreEqual(0, r.Step(1, 0.40f));
            Assert.AreEqual(1, r.Step(1, 0.49f), "then every 0.12 s");
            Assert.AreEqual(0, r.Step(0, 0.5f));
            Assert.AreEqual(-1, r.Step(-1, 0.51f));
        }

        /// <summary>Review finding I1: W held while walking must not steer a menu that just opened.</summary>
        [Test]
        public void Latched_HeldDirectionIgnoredUntilReleased()
        {
            var r = new NavRepeater();
            r.Latch(1);
            Assert.AreEqual(0, r.Step(1, 0f));
            Assert.AreEqual(0, r.Step(1, 5f), "no auto-repeat while still held");
            Assert.AreEqual(0, r.Step(0, 5.1f));
            Assert.AreEqual(1, r.Step(1, 5.2f), "a fresh press after release works");
        }

        [Test]
        public void Latched_OtherDirectionStillWorks()
        {
            var r = new NavRepeater();
            r.Latch(1);
            Assert.AreEqual(-1, r.Step(-1, 0f));
        }

        [Test]
        public void LatchNeutral_ChangesNothing()
        {
            var r = new NavRepeater();
            r.Latch(0);
            Assert.AreEqual(1, r.Step(1, 0f));
        }
    }
}
