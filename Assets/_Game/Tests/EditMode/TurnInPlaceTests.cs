using NUnit.Framework;
using Razef.Characters;
using Razef.Editor;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-01 §3.2: standing still, the model's yaw lags the camera-facing root (feet stay put), catches
    /// up past 60° at 300°/s with a side-step, never lags more than 120°, and snaps back (720°/s) once moving.</summary>
    public class TurnInPlaceTests
    {
        static TurnState Step(float offset, bool turning, float rootDelta, bool idle, float dt = 0.02f) =>
            TurnInPlace.Step(new TurnState { Offset = offset, Turning = turning }, rootDelta, idle, dt);

        [Test]
        public void Step_IdleHoldsTheFeet()
        {
            var s = Step(0f, false, 30f, true);
            Assert.AreEqual(-30f, s.Offset, 1e-4f);
            Assert.IsFalse(s.Turning);
        }

        [Test]
        public void Step_CatchesUpPast60()
        {
            var s = Step(-50f, false, 20f, true); // -70: past the start angle
            Assert.IsTrue(s.Turning);
            Assert.AreEqual(-70f + TurnInPlace.TurnSpeed * 0.02f, s.Offset, 1e-3f, "turns back 6° this frame");
            for (int i = 0; i < 100 && s.Turning; i++) s = TurnInPlace.Step(s, 0f, true, 0.02f);
            Assert.IsFalse(s.Turning, "stops");
            Assert.Less(Mathf.Abs(s.Offset), TurnInPlace.StopAngle + 1e-3f);
        }

        [Test]
        public void Step_ClampsTheOffset() =>
            Assert.LessOrEqual(Mathf.Abs(Step(0f, false, 200f, true).Offset), TurnInPlace.MaxOffset + 1e-3f);

        /// <summary>Review minor: a fast mouse flick while running must not leave the model up to 180° off.</summary>
        [Test]
        public void Step_MovingAlsoClamps() =>
            Assert.LessOrEqual(Mathf.Abs(Step(0f, false, 200f, false).Offset), TurnInPlace.MaxOffset + 1e-3f);

        [Test]
        public void Step_MovingReturnsToZero()
        {
            var s = Step(-80f, true, 0f, false, 0.05f);
            Assert.AreEqual(-44f, s.Offset, 1e-3f);
            Assert.IsFalse(s.Turning);
        }

        [Test]
        public void Player_HasTurnInPlace()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPath);
            var model = prefab.GetComponent<CharacterAnimator>().animator.gameObject;
            Assert.IsNotNull(model.GetComponent<TurnInPlace>());
        }
    }
}
