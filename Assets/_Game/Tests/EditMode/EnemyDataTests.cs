using NUnit.Framework;
using Razef.AI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class EnemyDataTests
    {
        [TestCase("vanguard", 60f, 15f, 3.5f, 2f, 110f, 12f, 1.5f, 0.4f)]
        [TestCase("vanguard_elite", 120f, 20f, 3.5f, 2f, 110f, 12f, 1.5f, 0.4f)]
        [TestCase("shooter", 40f, 10f, 4f, 12f, 90f, 18f, 1.2f, 0f)]
        [TestCase("flanker", 30f, 12f, 6f, 1.5f, 140f, 12f, 1.0f, 0.2f)]
        public void Enemy_MatchesSpec(string id, float hp, float damage, float speed, float range,
            float fov, float view, float cooldown, float windup)
        {
            var e = LoadEnemy(id);
            Assert.AreEqual(hp, e.maxHP, 1e-4f, "maxHP");
            Assert.AreEqual(damage, e.damage, 1e-4f, "damage");
            Assert.AreEqual(speed, e.moveSpeed, 1e-4f, "moveSpeed");
            Assert.AreEqual(range, e.attackRange, 1e-4f, "attackRange");
            Assert.AreEqual(fov, e.fovAngle, 1e-4f, "fovAngle");
            Assert.AreEqual(view, e.viewDistance, 1e-4f, "viewDistance");
            Assert.AreEqual(cooldown, e.attackCooldown, 1e-4f, "attackCooldown");
            Assert.AreEqual(windup, e.windup, 1e-4f, "windup");
        }

        [Test]
        public void Archetypes_AndSpecials()
        {
            Assert.AreEqual(EnemyArchetype.Vanguard, LoadEnemy("vanguard").archetype);
            var elite = LoadEnemy("vanguard_elite");
            Assert.AreEqual(EnemyArchetype.Vanguard, elite.archetype);
            Assert.IsTrue(elite.isElite);
            Assert.AreEqual(1.3f, elite.scale, 1e-4f);
            var shooter = LoadEnemy("shooter");
            Assert.AreEqual(EnemyArchetype.Shooter, shooter.archetype);
            Assert.IsTrue(shooter.IsRanged);
            Assert.AreEqual(12f, shooter.projectileSpeed, 1e-4f);
            Assert.AreEqual(EnemyArchetype.Flanker, LoadEnemy("flanker").archetype);
            Assert.IsFalse(LoadEnemy("flanker").IsRanged);
        }
    }
}
