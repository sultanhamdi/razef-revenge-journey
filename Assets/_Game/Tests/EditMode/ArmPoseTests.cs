using System.Collections.Generic;
using NUnit.Framework;
using Razef.Characters;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-08 pose busur dan tebasan pedang: two-bone IK, the sideways sword slash, the bow draw.</summary>
    public class ArmPoseTests
    {
        readonly List<GameObject> made = new List<GameObject>();
        Transform upper, lower, end;

        [SetUp]
        public void SetUp()
        {
            upper = new GameObject("Upper").transform;
            lower = new GameObject("Lower").transform;
            end = new GameObject("Hand").transform;
            lower.SetParent(upper, false);
            lower.localPosition = new Vector3(0f, -0.4f, 0f);
            end.SetParent(lower, false);
            end.localPosition = new Vector3(0f, -0.3f, 0f);
            made.Add(upper.gameObject);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in made) if (go != null) Object.DestroyImmediate(go);
            made.Clear();
        }

        // ---------- two-bone IK ----------

        [Test]
        public void IK_ReachesAReachableTarget_KeepingBoneLengths()
        {
            var target = new Vector3(0.3f, -0.2f, 0.3f);
            TwoBoneIK.Solve(upper, lower, end, target, new Vector3(0f, -1f, -1f), 1f);
            Assert.Less(Vector3.Distance(end.position, target), 1e-3f);
            Assert.AreEqual(0.4f, Vector3.Distance(upper.position, lower.position), 1e-4f);
            Assert.AreEqual(0.3f, Vector3.Distance(lower.position, end.position), 1e-4f);
        }

        [Test]
        public void IK_ElbowBendsTowardTheHint()
        {
            var target = new Vector3(0f, 0f, 0.5f);
            TwoBoneIK.Solve(upper, lower, end, target, new Vector3(0f, -1f, 0.25f), 1f);
            Assert.Less(lower.position.y, -0.05f, "elbow below the shoulder-hand line (hint down)");
            TwoBoneIK.Solve(upper, lower, end, target, new Vector3(0f, 1f, 0.25f), 1f);
            Assert.Greater(lower.position.y, 0.05f, "elbow above (hint up)");
            Assert.Less(Vector3.Distance(end.position, target), 1e-3f);
        }

        [Test]
        public void IK_TooFar_StraightensTheArmTowardTheTarget()
        {
            var target = new Vector3(2f, 0f, 0f);
            TwoBoneIK.Solve(upper, lower, end, target, Vector3.down, 1f);
            Assert.Less(Vector3.Distance(end.position, new Vector3(0.7f, 0f, 0f)), 2e-3f);
        }

        [Test]
        public void IK_WeightZero_LeavesTheAnimatedPose_HalfWeightIsBetween()
        {
            Vector3 before = end.position;
            TwoBoneIK.Solve(upper, lower, end, new Vector3(0.3f, -0.2f, 0.3f), Vector3.back, 0f);
            Assert.Less(Vector3.Distance(end.position, before), 1e-5f);
            TwoBoneIK.Solve(upper, lower, end, new Vector3(0.5f, 0f, 0f), Vector3.back, 0.5f);
            float d = Vector3.Distance(end.position, before);
            Assert.Greater(d, 0.05f);
            Assert.Greater(Vector3.Distance(end.position, new Vector3(0.5f, 0f, 0f)), 0.05f);
        }

        // ---------- sword slash ----------

        [Test]
        public void Slash_WindsRight_CrossesTheFrontAtImpact_EndsLeft()
        {
            const float w = 0.12f;
            Assert.AreEqual(SwordSlash.WindAngle, SwordSlash.Angle(0f, w), 1e-3f);
            Assert.AreEqual(SwordSlash.WindAngle, SwordSlash.Angle(w * SwordSlash.WindFraction, w), 1e-3f);
            Assert.AreEqual(0f, SwordSlash.Angle(w, w), 1e-3f, "the blade is in front when the hit lands");
            Assert.AreEqual(SwordSlash.EndAngle, SwordSlash.Angle(SwordSlash.End(w), w), 1e-3f);
            Assert.AreEqual(SwordSlash.EndAngle, SwordSlash.Angle(5f, w), 1e-3f);
            Assert.Greater(SwordSlash.WindAngle, 90f, "wound back to the right");
            Assert.Less(SwordSlash.EndAngle, -60f, "follows through to the left");
            // Same sweep speed before and after the impact.
            float speed = SwordSlash.WindAngle / (w * (1f - SwordSlash.WindFraction));
            Assert.AreEqual(w + -SwordSlash.EndAngle / speed, SwordSlash.End(w), 1e-4f);
        }

        [Test]
        public void Slash_Weight_RampsIn_Holds_ThenHandsBackToTheClip()
        {
            const float w = 0.12f;
            float end = SwordSlash.End(w);
            Assert.AreEqual(0f, SwordSlash.Weight(-0.01f, w));
            Assert.AreEqual(0.5f, SwordSlash.Weight(w * SwordSlash.WindFraction * 0.5f, w), 1e-3f);
            Assert.AreEqual(1f, SwordSlash.Weight(w, w));
            Assert.AreEqual(1f, SwordSlash.Weight(end, w));
            Assert.AreEqual(0.5f, SwordSlash.Weight(end + SwordSlash.Recover * 0.5f, w), 1e-3f);
            Assert.AreEqual(0f, SwordSlash.Weight(end + SwordSlash.Recover + 0.01f, w));
            Assert.IsTrue(SwordSlash.IsDone(end + SwordSlash.Recover + 0.01f, w));
        }

        // ---------- spear thrust ----------

        [Test]
        public void SpearThrust_LevelsTheSpearBeforeTheHit_HoldsThrough_ThenLetsGo()
        {
            const float w = 0.2f;
            Assert.AreEqual(0f, SpearThrust.Weight(-0.01f, w));
            Assert.AreEqual(0.5f, SpearThrust.Weight(w * SpearThrust.RampFraction * 0.5f, w), 1e-3f);
            Assert.AreEqual(1f, SpearThrust.Weight(w * SpearThrust.RampFraction, w), 1e-3f);
            Assert.AreEqual(1f, SpearThrust.Weight(w, w), 1e-4f, "level when the hit and the VFX leave the tip");
            Assert.AreEqual(1f, SpearThrust.Weight(w + SpearThrust.Hold, w), 1e-4f);
            Assert.AreEqual(0.5f, SpearThrust.Weight(w + SpearThrust.Hold + SpearThrust.Recover * 0.5f, w), 1e-3f);
            Assert.AreEqual(0f, SpearThrust.Weight(w + SpearThrust.Hold + SpearThrust.Recover + 0.01f, w));
            Assert.IsFalse(SpearThrust.IsDone(w + SpearThrust.Hold, w));
            Assert.IsTrue(SpearThrust.IsDone(w + SpearThrust.Hold + SpearThrust.Recover + 0.01f, w));
        }

        // ---------- bow draw ----------

        static void Run(BowDraw bow, float seconds, bool aiming)
        {
            for (float t = 0f; t < seconds - 1e-5f; t += 0.02f) bow.Tick(0.02f, aiming);
        }

        [Test]
        public void Bow_Aiming_RaisesAndDrawsAndHolds()
        {
            var bow = new BowDraw();
            Assert.AreEqual(0f, bow.Raise);
            Run(bow, BowDraw.RaiseIn + 0.02f, true);
            Assert.AreEqual(1f, bow.Raise, 1e-4f);
            Run(bow, BowDraw.DrawTime, true);
            Assert.AreEqual(1f, bow.Draw, 1e-4f);
            Assert.IsTrue(bow.ArrowNocked);
            Run(bow, 2f, true);
            Assert.AreEqual(1f, bow.Draw, 1e-4f, "held while aiming");
        }

        [Test]
        public void Bow_Click_DrawsFullyByTheRelease_ThenTheStringSnapsStraight()
        {
            var bow = new BowDraw();
            bow.OnShotStarted(0.1f);
            Run(bow, 0.06f, false);
            Assert.AreEqual(0.6f, bow.Draw, 0.05f);
            Assert.AreEqual(bow.Draw, bow.Raise, 0.05f, "the bow comes up with the draw");
            Run(bow, 0.04f, false);
            Assert.AreEqual(1f, bow.Draw, 1e-4f);
            Assert.AreEqual(1f, bow.Raise, 1e-4f);
            bow.OnReleased();
            Assert.AreEqual(0f, bow.Draw);
            Assert.IsFalse(bow.ArrowNocked);
            Run(bow, BowDraw.HoldAfterShot - 0.1f, false);
            Assert.AreEqual(1f, bow.Raise, 1e-4f, "stays up between shots");
            Run(bow, 0.1f + BowDraw.RaiseOut + 0.04f, false);
            Assert.AreEqual(0f, bow.Raise, 1e-4f, "then lowers");
        }

        [Test]
        public void Bow_AfterAShotWhileAiming_RedrawsAfterTheSlack()
        {
            var bow = new BowDraw();
            Run(bow, 0.5f, true);
            bow.OnShotStarted(0.1f);
            Run(bow, 0.1f, true);
            Assert.AreEqual(1f, bow.Draw, 1e-4f, "already drawn: stays full");
            bow.OnReleased();
            Run(bow, BowDraw.Slack - 0.02f, true);
            Assert.AreEqual(0f, bow.Draw, "string slack before the next arrow");
            Run(bow, 0.02f + BowDraw.DrawTime + 0.02f, true);
            Assert.AreEqual(1f, bow.Draw, 1e-4f);
        }

        [Test]
        public void Bow_CancelledShot_DropsTheDraw()
        {
            var bow = new BowDraw();
            bow.OnShotStarted(0.1f);
            Run(bow, 0.06f, false);
            bow.OnCancelled();
            Assert.AreEqual(0f, bow.Draw);
            Run(bow, 0.2f, false);
            Assert.AreEqual(0f, bow.Draw, "no draw resumes without aiming");
        }

        [Test]
        public void BowString_NockFollowsTheHandWithTheDraw()
        {
            var top = new Vector3(0f, 1f, 0f);
            var bottom = new Vector3(0f, -1f, 0f);
            var hand = new Vector3(0f, 0f, -0.5f);
            Assert.AreEqual(Vector3.zero, BowDraw.Nock(top, bottom, hand, 0f));
            Assert.AreEqual(hand, BowDraw.Nock(top, bottom, hand, 1f));
            Assert.AreEqual(new Vector3(0f, 0f, -0.25f), BowDraw.Nock(top, bottom, hand, 0.5f));
        }

        // ---------- data and prefab ----------

        [TestCase("bow", true)]
        [TestCase("sword", false)]
        [TestCase("spear", false)]
        [TestCase("staff", false)]
        public void OnlyTheBow_IsHeldInTheLeftHand(string id, bool left)
        {
            Assert.AreEqual(left, LoadWeapon(id).heldInLeftHand);
        }

        [Test]
        public void PlayerModel_HasArmPose_AfterAimLook()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Game/Prefabs/Player/Player.prefab");
            var animator = player.GetComponentInChildren<Animator>();
            Assert.IsNotNull(animator.GetComponent<ArmPose>(), "ArmPose on the model");
            int Order(System.Type t)
            {
                var a = (DefaultExecutionOrder)System.Attribute.GetCustomAttribute(t, typeof(DefaultExecutionOrder));
                return a != null ? a.order : 0;
            }
            Assert.Greater(Order(typeof(ArmPose)), Order(typeof(AimLook)));
            Assert.Greater(Order(typeof(ArmPose)), Order(typeof(TurnInPlace)));
        }
    }
}
