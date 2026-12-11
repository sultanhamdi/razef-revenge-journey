using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-11 §4: the new weapon grows in with a small overshoot over 0.3 s, the HUD flashes and fades.</summary>
    public class SwapPopTests
    {
        [Test]
        public void Scale_GrowsFromZero_OvershootsAndSettles()
        {
            Assert.AreEqual(0f, SwapPop.Scale(0f), 1e-4f);
            Assert.AreEqual(1f, SwapPop.Scale(SwapPop.Duration), 1e-4f);
            Assert.AreEqual(1f, SwapPop.Scale(5f), 1e-4f);
            Assert.AreEqual(1.1f, SwapPop.Scale(SwapPop.GrowTime), 1e-4f, "peak");
            float last = -1f;
            for (float t = 0f; t <= SwapPop.GrowTime; t += 0.01f)
            {
                Assert.GreaterOrEqual(SwapPop.Scale(t), last - 1e-5f, "grows until the peak");
                last = SwapPop.Scale(t);
            }
        }

        [Test]
        public void Flash_FadesOut()
        {
            Assert.AreEqual(1f, SwapPop.Flash(0f), 1e-4f);
            Assert.AreEqual(0f, SwapPop.Flash(SwapPop.Duration), 1e-4f);
            Assert.AreEqual(0f, SwapPop.Flash(-1f), 1e-4f, "not swapping");
        }
    }
}
