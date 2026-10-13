using NUnit.Framework;
using Razef.AI;
using UnityEngine;

namespace Razef.Tests
{
    public class FlankMathTests
    {
        static void AreClose(Vector3 expected, Vector3 actual) =>
            Assert.Less(Vector3.Distance(expected, actual), 1e-3f, $"expected {expected} got {actual}");

        [Test]
        public void Side90()
        {
            AreClose(new Vector3(3, 0, 0), FlankMath.FlankPoint(Vector3.zero, Vector3.forward, +1, 90f, 3f));
            AreClose(new Vector3(-3, 0, 0), FlankMath.FlankPoint(Vector3.zero, Vector3.forward, -1, 90f, 3f));
        }

        [Test]
        public void Angle180_IsDirectlyBehind()
        {
            AreClose(new Vector3(0, 0, -3), FlankMath.FlankPoint(Vector3.zero, Vector3.forward, +1, 180f, 3f));
            AreClose(new Vector3(0, 0, -3), FlankMath.FlankPoint(Vector3.zero, Vector3.forward, -1, 180f, 3f));
        }

        [Test]
        public void ZeroForward_UsesWorldForward() =>
            AreClose(new Vector3(3, 0, 0), FlankMath.FlankPoint(Vector3.zero, Vector3.zero, +1, 90f, 3f));

        [Test]
        public void IgnoresPlayerHeight_AndTilt() =>
            AreClose(new Vector3(3, 1, 0), FlankMath.FlankPoint(new Vector3(0, 1, 0), new Vector3(0, -0.5f, 1), +1, 90f, 3f));

        [Test]
        public void IsBehind()
        {
            Assert.IsTrue(FlankMath.IsBehind(Vector3.zero, Vector3.forward, new Vector3(0, 0, -2), 90f));
            Assert.IsTrue(FlankMath.IsBehind(Vector3.zero, Vector3.forward, new Vector3(2, 0, 0), 90f));
            Assert.IsFalse(FlankMath.IsBehind(Vector3.zero, Vector3.forward, new Vector3(0, 0, 2), 90f));
        }
    }
}
