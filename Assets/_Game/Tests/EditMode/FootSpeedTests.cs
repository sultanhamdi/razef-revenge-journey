using NUnit.Framework;
using Razef.Editor;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>The builder times the player's run clips from their feet: a planted foot slides back under the body at the
    /// speed the body moves.</summary>
    public class FootSpeedTests
    {
        /// <summary>One 1 s loop: each foot stands for half of it, sliding back 1 m (2 m/s), then swings forward lifted.</summary>
        static Vector3[] Foot(int n, int phase)
        {
            var foot = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                int k = (i + phase) % n;
                float t = (float)k / n;
                foot[i] = k < n / 2
                    ? new Vector3(0.2f, 0.1f, 0.5f - 2f * t)                                            // stance
                    : new Vector3(0.2f, 0.1f + 0.2f * Mathf.Sin(Mathf.PI * (t - 0.5f) * 2f), -0.5f + 2f * (t - 0.5f)); // swing
            }
            return foot;
        }

        [Test]
        public void BodyMovesOppositeThePlantedFoot()
        {
            const int n = 100;
            var gait = FootSpeed.FromFeet(Foot(n, 0), Foot(n, n / 2), 1f / n);
            Assert.AreEqual(2f, gait.Velocity.z, 0.05f, "forward at 2 m/s");
            Assert.AreEqual(0f, gait.Velocity.x, 1e-4f);
            Assert.AreEqual(0f, gait.Velocity.y, 1e-4f, "height ignored");
            Assert.AreEqual(0.25f, gait.LeftMidStance, 0.03f, "left foot is mid-stance a quarter into the loop");
        }

        [Test]
        public void FeetThatNeverLift_AreNoGait()
        {
            var still = new Vector3[50];
            Assert.AreEqual(Vector3.zero, FootSpeed.FromFeet(still, still, 0.02f).Velocity);
        }
    }
}
