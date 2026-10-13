using NUnit.Framework;
using Razef.Combat;
using UnityEngine;

namespace Razef.Tests
{
    // Origin (0,0,0), facing +Z.
    public class HitMathTests
    {
        static bool Arc(Vector3 target) => HitMath.IsInArc(Vector3.zero, Vector3.forward, target, 2.5f, 90f);
        static bool Pierce(Vector3 target) => HitMath.IsInPierceLine(Vector3.zero, Vector3.forward, target, 4.5f, 1f);

        [Test] public void Arc_Ahead_InRange_True() => Assert.IsTrue(Arc(new Vector3(0, 0, 2)));
        [Test] public void Arc_EdgeAngle_Inclusive() => Assert.IsTrue(Arc(new Vector3(1, 0, 1)));
        [Test] public void Arc_TooFar_False() => Assert.IsFalse(Arc(new Vector3(2, 0, 2)));
        [Test] public void Arc_Behind_False() => Assert.IsFalse(Arc(new Vector3(0, 0, -1)));
        [Test] public void Arc_IgnoresHeight() => Assert.IsTrue(Arc(new Vector3(0, 1.5f, 2)));

        [Test] public void Pierce_OnLine_True() => Assert.IsTrue(Pierce(new Vector3(0, 0, 4)));
        [Test] public void Pierce_OutsideHalfWidth_False() => Assert.IsFalse(Pierce(new Vector3(0.6f, 0, 2)));
        [Test] public void Pierce_BeyondLength_False() => Assert.IsFalse(Pierce(new Vector3(0, 0, 5)));
        [Test] public void Pierce_Behind_False() => Assert.IsFalse(Pierce(new Vector3(0, 0, -0.5f)));
    }
}
