using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §1.2: a ring around the crosshair fills with the bow's draw and pops bright when full.</summary>
    public class DrawRingTests
    {
        [TestCase(0f, 0f)]
        [TestCase(0.5f, 0.5f)]
        [TestCase(1f, 1f)]
        [TestCase(1.5f, 1f)]
        public void Fill_IsTheDraw(float draw, float fill) => Assert.AreEqual(fill, DrawRing.Fill(draw), 1e-4f);

        [Test]
        public void Pop_OnlyWhenFull_ThenSettles()
        {
            Assert.AreEqual(1f, DrawRing.Scale(-1f), 1e-4f, "not full yet");
            Assert.AreEqual(DrawRing.PopScale, DrawRing.Scale(0f), 1e-4f, "just full");
            Assert.Greater(DrawRing.PopScale, 1f);
            Assert.AreEqual(1f, DrawRing.Scale(DrawRing.PopTime), 1e-4f);
            Assert.AreEqual(1f, DrawRing.Scale(5f), 1e-4f);
        }

        [Test]
        public void Bright_OnlyWhenFull()
        {
            Assert.IsFalse(DrawRing.IsFull(0.99f));
            Assert.IsTrue(DrawRing.IsFull(1f));
            // 30 frames of 0.02 s sum to 0.9999992, not 1: a 0.6 s draw must still count as full.
            Assert.IsTrue(DrawRing.IsFull(0.9999992f));
        }
    }
}
