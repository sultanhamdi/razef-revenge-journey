using NUnit.Framework;
using Razef.Combat;
using Razef.Core;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    // Review finding m2: player attacks must not pass through walls, or the Shooter's cover is meaningless.
    public class AttackLineOfSightTests
    {
        GameObject target, wall;
        Health health;

        [SetUp]
        public void SetUp()
        {
            target = new GameObject("Target") { layer = Layers.Enemy };
            target.transform.position = new Vector3(0f, 0f, 2.5f);
            var capsule = target.AddComponent<CapsuleCollider>();
            capsule.center = new Vector3(0f, 1f, 0f);
            capsule.height = 2f;
            health = target.AddComponent<Health>();
            health.team = Team.Enemy;
            health.Initialize(1000f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(target);
            if (wall != null) Object.DestroyImmediate(wall);
        }

        void AddWallBetween()
        {
            wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.layer = Layers.Obstacle;
            wall.transform.position = new Vector3(0f, 1.5f, 1.2f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.4f);
        }

        void Attack(string weaponId)
        {
            Physics.SyncTransforms();
            WeaponAttackExecutor.Execute(new AttackRequest
            {
                Stats = Compute(LoadWeapon(weaponId)),
                Origin = Vector3.zero,
                Direction = Vector3.forward,
                Team = Team.Player,
            });
        }

        [TestCase("hammer")] [TestCase("sword")] [TestCase("spear")]
        public void MeleeHits_WithClearLine(string weaponId)
        {
            Attack(weaponId);
            Assert.Less(health.Current, 1000f);
        }

        [TestCase("hammer")] [TestCase("sword")] [TestCase("spear")]
        public void MeleeBlocked_ByWall(string weaponId)
        {
            AddWallBetween();
            Attack(weaponId);
            Assert.AreEqual(1000f, health.Current);
        }
    }
}
