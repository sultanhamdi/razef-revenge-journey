using NUnit.Framework;
using Razef.Player;
using UnityEngine;

namespace Razef.Tests
{
    public class AimMathTests
    {
        [Test]
        public void RayDown_HitsGround()
        {
            var ray = new Ray(new Vector3(0, 10, 0), new Vector3(1, -1, 0).normalized);
            Assert.IsTrue(AimMath.TryGetAimPoint(ray, 0f, out var point));
            Assert.Less(Vector3.Distance(new Vector3(10, 0, 0), point), 1e-3f);
        }

        [Test]
        public void ParallelRay_ReturnsFalse() =>
            Assert.IsFalse(AimMath.TryGetAimPoint(new Ray(new Vector3(0, 10, 0), Vector3.right), 0f, out _));

        // Review finding m5 (Review Focus 5): a NaN ray (e.g. zero-size viewport) must not produce a NaN aim point.
        [Test]
        public void NaNRay_ReturnsFalse()
        {
            var ray = new Ray(new Vector3(float.NaN, 10f, 0f), new Vector3(0f, -1f, 0f));
            Assert.IsFalse(AimMath.TryGetAimPoint(ray, 0f, out _));
            var ray2 = new Ray(new Vector3(0f, 10f, 0f), new Vector3(float.NaN, -1f, 0f));
            Assert.IsFalse(AimMath.TryGetAimPoint(ray2, 0f, out _));
        }

        [Test]
        public void UpwardRay_ReturnsFalse() =>
            Assert.IsFalse(AimMath.TryGetAimPoint(new Ray(new Vector3(0, 10, 0), Vector3.up), 0f, out _));
    }
}
