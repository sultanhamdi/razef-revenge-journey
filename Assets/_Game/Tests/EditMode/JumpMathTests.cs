using NUnit.Framework;
using Razef.Player;

namespace Razef.Tests
{
    /// <summary>Spec 2026-11-19 §3.2–3.4: a 1 m jump at 19 m/s², coyote time and jump buffer of 0.1 s, dodge only on
    /// the ground with a hop that lands as the dash ends.</summary>
    public class JumpMathTests
    {
        [Test]
        public void TakeOff_ReachesTheApex()
        {
            Assert.AreEqual(6.164f, JumpMath.TakeOffSpeed(1f, 19f), 1e-3f);
            Assert.AreEqual(0.649f, JumpMath.AirTime(1f, 19f), 1e-3f);
        }

        /// <summary>Ground jump within coyote time; one air (double) jump after that; a press is held for the buffer time.</summary>
        [Test]
        public void NextJump_GroundThenOneAirJump()
        {
            Assert.AreEqual(JumpKind.Ground, JumpMath.NextJump(0.05f, false, 0, 0.05f, false), "just off the edge, pressed just now");
            Assert.AreEqual(JumpKind.Air, JumpMath.NextJump(0.3f, true, 0, 0f, false), "second press in the air: double jump");
            Assert.AreEqual(JumpKind.Air, JumpMath.NextJump(0.15f, false, 0, 0f, false), "walked off an edge past coyote time: the air jump");
            Assert.AreEqual(JumpKind.None, JumpMath.NextJump(0.3f, true, 1, 0f, false), "air jump used");
            Assert.AreEqual(JumpKind.None, JumpMath.NextJump(0f, false, 0, 0.15f, false), "pressed too early");
            Assert.AreEqual(JumpKind.None, JumpMath.NextJump(0f, false, 0, 0f, true), "dodging");
            Assert.AreEqual(JumpKind.Ground, JumpMath.NextJump(0f, false, 0, 0.05f, false), "buffered press on landing");
        }

        [Test]
        public void AirJump_IsLowerThanTheGroundJump()
        {
            Assert.AreEqual(0.8f, PlayerController.AirJumpHeight, 1e-4f);
            Assert.AreEqual(1, PlayerController.MaxAirJumps);
            Assert.AreEqual(5.514f, JumpMath.TakeOffSpeed(PlayerController.AirJumpHeight, PlayerController.Gravity), 1e-3f);
        }

        /// <summary>Dodge on the ground any time off cooldown; in the air once per jump (air dash).</summary>
        [Test]
        public void ShouldDodge_OnTheGround_OrOnceInTheAir()
        {
            Assert.IsTrue(JumpMath.ShouldDodge(true, true, 0f, false));
            Assert.IsTrue(JumpMath.ShouldDodge(true, false, 0f, false), "air dash");
            Assert.IsFalse(JumpMath.ShouldDodge(true, false, 0f, true), "air dash used");
            Assert.IsFalse(JumpMath.ShouldDodge(true, true, 0.5f, false), "cooling down");
            Assert.IsFalse(JumpMath.ShouldDodge(false, true, 0f, false), "not pressed");
        }

        /// <summary>Review minor: at very high frame rates 2 m/s × dt drops under CharacterController.minMoveDistance
        /// (0.001 m), Move is skipped and the ground flickers. The stick step never goes below 0.01 m.</summary>
        [Test]
        public void GroundStick_NeverBelowTheMinimumMove()
        {
            Assert.AreEqual(-0.04f, JumpMath.GroundStickStep(2f, 0.02f), 1e-5f);
            Assert.AreEqual(-0.01f, JumpMath.GroundStickStep(2f, 0.0004f), 1e-5f, "2500 fps");
        }

        [Test]
        public void DodgeHop_LandsWhenTheDashEnds()
        {
            float hop = JumpMath.DodgeHopSpeed(19f, 0.2f);
            Assert.AreEqual(1.9f, hop, 1e-4f);
            Assert.AreEqual(0.2f, 2f * hop / 19f, 1e-4f);
        }
    }
}
