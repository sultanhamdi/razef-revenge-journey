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

        /// <summary>The weapon mount sits under a tiny hand bone, so its rest scale is about 90, not 1: the pop scales
        /// that rest scale and ends exactly on it (a swap once left the weapon at 1% size).</summary>
        [Test]
        public void MountScale_IsRelativeToTheRestScale()
        {
            var rest = new UnityEngine.Vector3(89.87f, 89.87f, 89.87f);
            Assert.AreEqual(0f, SwapPop.MountScale(rest, 0f).x, 1e-4f);
            Assert.AreEqual(89.87f * 1.1f, SwapPop.MountScale(rest, SwapPop.GrowTime).x, 1e-3f);
            Assert.AreEqual(rest, SwapPop.MountScale(rest, SwapPop.Duration));
            Assert.AreEqual(rest, SwapPop.MountScale(rest, 10f));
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
