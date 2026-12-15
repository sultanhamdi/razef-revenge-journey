using NUnit.Framework;
using Razef.AI;
using Razef.AI.ML;
using UnityEngine;

namespace Razef.Tests
{
    public class MLAgentsMathTests
    {
        [Test]
        public void SquadObservations_AreNormalizedAndRotationInvariant()
        {
            var bufNorth = new float[CombatObservationMath.SquadObservationSize];
            var bufEast = new float[CombatObservationMath.SquadObservationSize];

            // Scenario 1: player at origin facing North (+Z), enemy behind at (2, 0, -4), ally in front-left at (-2, 0, 3)
            CombatObservationMath.FillSquadObservations(
                bufNorth,
                selfPos: new Vector3(2f, 0f, -4f),
                selfVel: new Vector3(-3f, 0f, 3f),
                maxSpeed: 6f,
                attackReady: true,
                playerPos: Vector3.zero,
                playerForward: Vector3.forward,
                hasNearestAlly: true,
                nearestAllyPos: new Vector3(-2f, 0f, 3f),
                playerBusyWithAllyOrOpening: true);

            // Scenario 2: exact same geometry rotated +90 deg clockwise around Y (player facing East +X)
            Quaternion rot = Quaternion.Euler(0f, 90f, 0f);
            CombatObservationMath.FillSquadObservations(
                bufEast,
                selfPos: rot * new Vector3(2f, 0f, -4f),
                selfVel: rot * new Vector3(-3f, 0f, 3f),
                maxSpeed: 6f,
                attackReady: true,
                playerPos: Vector3.zero,
                playerForward: rot * Vector3.forward,
                hasNearestAlly: true,
                nearestAllyPos: rot * new Vector3(-2f, 0f, 3f),
                playerBusyWithAllyOrOpening: true);

            for (int i = 0; i < CombatObservationMath.SquadObservationSize; i++)
            {
                Assert.That(bufNorth[i], Is.InRange(-1f, 1f), $"obs[{i}] out of bounds");
                Assert.AreEqual(bufNorth[i], bufEast[i], 1e-4f, $"obs[{i}] must be rotation invariant");
            }

            Assert.Less(bufNorth[1], 0f, "localZ < 0 when behind player");
            Assert.Less(bufNorth[3], 0f, "frontAlignment < 0 when behind player");
            Assert.Less(bufNorth[7], 0f, "allyAlignment < 0 when opposite side (Pincer)");
            Assert.AreEqual(1f, bufNorth[9], 1e-4f, "playerBusyWithAllyOrOpening flag");
        }

        [Test]
        public void LocalActionToWorldDirection_RoundTripsWithWorldDirectionToLocalAction()
        {
            Vector3 playerFwd = new Vector3(1f, 0f, 1f).normalized;
            Vector3 world = CombatObservationMath.LocalActionToWorldDirection(0.6f, -0.8f, playerFwd);
            Vector2 local = CombatObservationMath.WorldDirectionToLocalAction(world, playerFwd);

            Assert.AreEqual(0.6f, local.x, 1e-4f);
            Assert.AreEqual(-0.8f, local.y, 1e-4f);
        }

        [Test]
        public void DdaSteeringModulation_PreservesDirectionAtMaxSkillAndSoftensAtLowSkill()
        {
            Vector3 raw = Vector3.forward;
            Vector3 highSkill = CombatObservationMath.ApplyDdaSteeringModulation(raw, ddaSkill: 1f, signedNoiseUnit: 1f);
            Vector3 lowSkill = CombatObservationMath.ApplyDdaSteeringModulation(raw, ddaSkill: 0f, signedNoiseUnit: 1f);

            Assert.AreEqual(0f, Vector3.Angle(raw, highSkill), 1e-3f, "Skill=1 must not perturb RL direction");
            Assert.AreEqual(24f, Vector3.Angle(raw, lowSkill), 0.1f, "Skill=0 applies bounded 24 deg softening");
        }

        [Test]
        public void DragonObservations_AreNormalized()
        {
            var buf = new float[CombatObservationMath.DragonObservationSize];
            CombatObservationMath.FillDragonObservations(
                buf,
                distanceToPlayer: 7.5f,
                signedAngleDeg: -45f,
                selfHpPercent: 0.4f,
                enraged: true,
                clawReady: true,
                breathReady: false,
                gustReady: true,
                playerHpPercent: 0.8f,
                playerIsMelee: true,
                playerDamage: 30f);

            for (int i = 0; i < buf.Length; i++)
                Assert.That(buf[i], Is.InRange(-1f, 1f), $"dragon obs[{i}] out of bounds");

            Assert.AreEqual(0.5f, buf[0], 1e-4f);
            Assert.AreEqual(-0.25f, buf[1], 1e-4f);
            Assert.AreEqual(1f, buf[3], 1e-4f, "enraged flag");
            Assert.AreEqual(0f, buf[5], 1e-4f, "breath on cooldown");
        }

        [Test]
        public void DragonMapAction_MapsAllDiscreteBranches()
        {
            Assert.AreEqual(ActionId.Chase, DragonMLAgent.MapAction(DragonMLAgent.ActionChase));
            Assert.AreEqual(ActionId.DragonClaw, DragonMLAgent.MapAction(DragonMLAgent.ActionClaw));
            Assert.AreEqual(ActionId.FireBreath, DragonMLAgent.MapAction(DragonMLAgent.ActionBreath));
            Assert.AreEqual(ActionId.WingGust, DragonMLAgent.MapAction(DragonMLAgent.ActionGust));
        }

        [Test]
        public void EnemyLocomotionSpeed_StopsWalkInPlaceWhenPhysicallyBlocked()
        {
            Assert.AreEqual(0f, Razef.Characters.CharacterAnimator.EnemyLocomotionSpeed(3.5f, 0f), 1e-4f);
            Assert.AreEqual(0.2f, Razef.Characters.CharacterAnimator.EnemyLocomotionSpeed(3.5f, 0.2f), 1e-4f);
            Assert.AreEqual(3.5f, Razef.Characters.CharacterAnimator.EnemyLocomotionSpeed(3.5f, 4.0f), 1e-4f);
        }
    }
}
