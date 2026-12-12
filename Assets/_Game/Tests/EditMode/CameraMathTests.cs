using NUnit.Framework;
using Razef.Core;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Over-the-shoulder camera math (spec 2026-11-17 §3): camera-relative movement, crosshair attack direction,
    /// pitch limits, wall collision distance and the sensitivity slider.</summary>
    public class CameraMathTests
    {
        static void AssertVec(Vector3 expected, Vector3 actual)
        {
            Assert.AreEqual(expected.x, actual.x, 1e-4f, "x");
            Assert.AreEqual(expected.y, actual.y, 1e-4f, "y");
            Assert.AreEqual(expected.z, actual.z, 1e-4f, "z");
        }

        [Test] public void Move_ForwardFollowsCameraYaw() =>
            AssertVec(new Vector3(1, 0, 0), CameraMath.CameraRelativeMove(new Vector2(0, 1), 90f));

        [Test] public void Move_StrafeRightAtYaw0_IsPlusX() =>
            AssertVec(new Vector3(1, 0, 0), CameraMath.CameraRelativeMove(new Vector2(1, 0), 0f));

        [Test] public void Move_DiagonalIsClampedToOne() =>
            Assert.AreEqual(1f, CameraMath.CameraRelativeMove(new Vector2(1, 1), 0f).magnitude, 1e-4f);

        [Test] public void Attack_PointsAtFarAimPoint() =>
            AssertVec(new Vector3(0, 0, 1), CameraMath.AttackDirection(Vector3.zero, new Vector3(0, 5, 10), 90f));

        [Test] public void Attack_NearAimPoint_FallsBackToCameraForward() =>
            AssertVec(new Vector3(1, 0, 0), CameraMath.AttackDirection(Vector3.zero, new Vector3(0, 0, 1f), 90f));

        [Test] public void Attack_NaNAimPoint_FallsBackToCameraForward() =>
            AssertVec(new Vector3(0, 0, 1), CameraMath.AttackDirection(Vector3.zero, new Vector3(float.NaN, 0, 5), 0f));

        /// <summary>Review finding I1: a prop between the camera and the player must not catch the crosshair ray, or the
        /// attack would fly backward. The ray starts at the player's depth along the view.</summary>
        [Test] public void AimRay_StartsAtPlayerDepth()
        {
            var cameraRay = new Ray(new Vector3(0.6f, 2f, -5f), Vector3.forward);
            var ray = CameraMath.AimRayFrom(cameraRay, new Vector3(0f, 1.6f, 0f));
            AssertVec(new Vector3(0.6f, 2f, 0f), ray.origin);
            AssertVec(Vector3.forward, ray.direction);
        }

        [Test] public void AimRay_CameraAlreadyPastPlayer_IsUnchanged()
        {
            var cameraRay = new Ray(new Vector3(0f, 2f, 1f), Vector3.forward);
            AssertVec(new Vector3(0f, 2f, 1f), CameraMath.AimRayFrom(cameraRay, new Vector3(0f, 1.6f, 0f)).origin);
        }

        /// <summary>Ranged shots fly from where they leave the weapon straight to what the crosshair points at, in 3D
        /// (aiming up or down counts), not parallel to the body.</summary>
        [Test] public void Shot_GoesFromSpawnToAimPoint() =>
            AssertVec(new Vector3(0f, 0.6f, 0.8f), CameraMath.ShotDirection(new Vector3(0.3f, 1.4f, 0f), new Vector3(0.3f, 4.4f, 4f), Vector3.forward));

        [Test] public void Shot_ConvergesOnTheCrosshairFromAnOffsetHand()
        {
            var d = CameraMath.ShotDirection(new Vector3(0.5f, 1.2f, 0f), new Vector3(0f, 1.2f, 10f), Vector3.forward);
            Assert.Less(d.x, 0f, "turns in toward the crosshair point");
        }

        [Test] public void Shot_AimPointBehindTheHand_UsesCameraForward() =>
            AssertVec(new Vector3(0f, -0.6f, 0.8f), CameraMath.ShotDirection(new Vector3(0f, 1.2f, 0.5f), new Vector3(0f, 0f, 0.2f), new Vector3(0f, -0.6f, 0.8f)));

        [Test] public void Shot_AimPointTooClose_UsesCameraForward() =>
            AssertVec(Vector3.forward, CameraMath.ShotDirection(new Vector3(0f, 1.2f, 0f), new Vector3(0.1f, 1.2f, 0.3f), Vector3.forward));

        [Test] public void Shot_NaNAimPoint_UsesCameraForward() =>
            AssertVec(Vector3.forward, CameraMath.ShotDirection(Vector3.zero, new Vector3(float.NaN, 0f, 5f), Vector3.forward));

        /// <summary>Aim mode eases in and out at a constant rate over the blend time.</summary>
        [Test] public void Blend_MovesTowardTargetAtAConstantRate()
        {
            Assert.AreEqual(0.5f, CameraMath.MoveBlend(0f, 1f, 0.06f, 0.12f), 1e-4f);
            Assert.AreEqual(1f, CameraMath.MoveBlend(0.9f, 1f, 0.06f, 0.12f), 1e-4f, "never overshoots");
            Assert.AreEqual(0.5f, CameraMath.MoveBlend(1f, 0f, 0.06f, 0.12f), 1e-4f, "and back out");
            Assert.AreEqual(1f, CameraMath.MoveBlend(0f, 1f, 0.02f, 0f), 1e-4f, "zero time snaps");
        }

        [Test] public void Pitch_IsClamped()
        {
            Assert.AreEqual(60f, CameraMath.ClampPitch(80f, -35f, 60f));
            Assert.AreEqual(-35f, CameraMath.ClampPitch(-90f, -35f, 60f));
        }

        [Test] public void Distance_NoHitKeepsDesired() => Assert.AreEqual(4.5f, CameraMath.AllowedDistance(4.5f, 0f, false));

        [Test] public void Distance_HitPullsInWithPadding() => Assert.AreEqual(2.8f, CameraMath.AllowedDistance(4.5f, 3f, true), 1e-4f);

        [Test] public void Distance_CloseHitNeverPushesCameraThroughWall() =>
            Assert.AreEqual(0f, CameraMath.AllowedDistance(4.5f, 0.1f, true), 1e-4f);

        [Test] public void NextDistance_FollowsAWallExactlyAtWalkingSpeed() =>
            Assert.AreEqual(4.4f, CameraMath.NextDistance(4.5f, 4.4f, 0.02f, 0.15f, 20f), 1e-4f, "5 m/s backward = 0.1 m a frame");

        [Test] public void NextDistance_SpreadsASuddenBlockOverFrames()
        {
            float d = CameraMath.NextDistance(4.5f, 2f, 0.02f, 0.15f, 20f);
            Assert.AreEqual(4.1f, d, 1e-4f, "no cut on the first frame");
            for (int i = 0; i < 7; i++) d = CameraMath.NextDistance(d, 2f, 0.02f, 0.15f, 20f);
            Assert.AreEqual(2f, d, 1e-4f, "clear of the wall within 0.16 s");
        }

        /// <summary>Near a wall the camera used to swap shoulders every few frames, and enemies and furniture pushed it
        /// around (up to 1.9 m in one frame).</summary>
        [Test]
        public void CameraRig_KeepsTheRightShoulder_AndIgnoresEnemiesAndPushableProps()
        {
            var root = new GameObject("CameraRigScene");
            try
            {
                // Far from anything in the open scene.
                var origin = new Vector3(5000f, 0f, 5000f);
                var target = new GameObject("Target").transform;
                target.SetParent(root.transform);
                target.position = origin;
                var follow = new GameObject("Rig").AddComponent<CameraFollow>();
                follow.transform.SetParent(root.transform);
                follow.target = target;
                GameObject Box(string name, int layer, Vector3 at, Vector3 size)
                {
                    var go = new GameObject(name) { layer = layer };
                    go.transform.SetParent(root.transform);
                    go.transform.position = origin + at;
                    go.AddComponent<BoxCollider>().size = size;
                    return go;
                }
                Vector3 Placed()
                {
                    Physics.SyncTransforms();
                    follow.SnapToTarget();
                    return follow.transform.position - origin;
                }

                var free = Placed();
                Assert.AreEqual(0.9f, free.x, 1e-3f, "right shoulder in the open");

                Box("Enemy", Layers.Enemy, new Vector3(0.9f, 1f, -2f), new Vector3(1f, 4f, 1f));
                var prop = Box("Prop", Layers.Obstacle, new Vector3(0.9f, 1f, -1.5f), new Vector3(1f, 4f, 1f));
                prop.AddComponent<Rigidbody>().isKinematic = true;
                Assert.Less((Placed() - free).magnitude, 1e-3f, "an enemy and a pushable prop behind the player don't move the camera");

                Box("WallRight", Layers.Obstacle, new Vector3(1.2f, 2f, 0f), new Vector3(1f, 8f, 40f));
                var beside = Placed();
                Assert.That(beside.x, Is.InRange(0f, 0.5f), "slides toward the player, never to the left shoulder");
                Assert.AreEqual(free.z, beside.z, 0.01f, "and keeps its distance along the wall");

                Box("WallBehind", Layers.Obstacle, new Vector3(0f, 2f, -3f), new Vector3(40f, 8f, 1f));
                var behind = Placed();
                Assert.That(behind.z, Is.InRange(-2.4f, -1.5f), "stops in front of the wall behind");
                Assert.That(behind.x, Is.InRange(0f, beside.x), "same shoulder, closer in");
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test] public void NextDistance_EasesOutWithoutOvershoot()
        {
            float d = CameraMath.NextDistance(2f, 4.5f, 0.02f, 0.15f, 20f);
            Assert.Greater(d, 2f);
            Assert.Less(d, 4.5f);
            for (int i = 0; i < 200; i++) d = CameraMath.NextDistance(d, 4.5f, 0.02f, 0.15f, 20f);
            Assert.AreEqual(4.5f, d, 1e-3f);
        }

        [TestCase(0f, 0.25f)] [TestCase(0.5f, 1f)] [TestCase(1f, 2f)] [TestCase(-1f, 0.25f)] [TestCase(0.25f, 0.625f)]
        public void Sensitivity_MapsSlider(float slider, float expected) =>
            Assert.AreEqual(expected, CameraMath.SensitivityMultiplier(slider), 1e-4f);

        /// <summary>The camera rig's defaults are the spec's over-the-shoulder values (§3.1). The Game scene's camera
        /// stored only the old field names (pitch/distance), so it takes these defaults when it loads. (Opening the scene
        /// in a test crashed the Editor once, so the defaults are checked on a fresh component instead.)</summary>
        [Test]
        public void CameraRig_DefaultsAreOverTheShoulder()
        {
            var go = new GameObject("CameraRigDefaults");
            try
            {
                var follow = go.AddComponent<CameraFollow>();
                Assert.AreEqual(4.5f, follow.armLength, "arm length");
                Assert.AreEqual(0.9f, follow.shoulderOffset, "shoulder offset (beside the head, clear of the bow hand)");
                Assert.AreEqual(1.9f, follow.pivotHeight, "pivot height");
                Assert.AreEqual(2.2f, follow.aimArmLength, "aim: closer to the shoulder");
                Assert.AreEqual(1.0f, follow.aimShoulderOffset, "aim shoulder offset");
                Assert.AreEqual(60f, follow.normalFieldOfView, "normal FOV");
                Assert.AreEqual(45f, follow.aimFieldOfView, "aim FOV (zoom)");
                Assert.AreEqual(0.12f, follow.aimBlendTime, "aim blend time");
                Assert.AreEqual(0.7f, follow.aimSensitivityScale, "aim sensitivity");
                Assert.AreEqual(15f, follow.startPitch, "start pitch");
                Assert.AreEqual(-35f, follow.minPitch, "min pitch");
                Assert.AreEqual(60f, follow.maxPitch, "max pitch");
                Assert.AreEqual(0.25f, follow.collisionRadius, "collision radius");
                Assert.AreEqual(0.28f, follow.recoverTime, "camera recovers smoothly after clearing an obstruction");
                Assert.AreEqual(0.3f, follow.minHeight, "never below the floor");
                Assert.AreEqual(0.3f, follow.recoverDelay, "waits before backing out again");
                Assert.AreEqual(Layers.Mask(Layers.Obstacle), CameraFollow.CollisionMask, "only walls and fixed obstacles push the camera in");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
