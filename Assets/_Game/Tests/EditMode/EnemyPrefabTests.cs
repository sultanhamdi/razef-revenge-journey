using NUnit.Framework;
using Razef.AI;
using Razef.Combat;
using Razef.Core;
using UnityEngine;
using UnityEngine.AI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class EnemyPrefabTests
    {
        [TestCase("vanguard")] [TestCase("vanguard_elite")] [TestCase("shooter")] [TestCase("flanker")]
        public void EnemyPrefab_HasModuleStack(string id)
        {
            var prefab = LoadEnemy(id).prefab;
            Assert.IsNotNull(prefab, "prefab");
            Assert.AreEqual(Layers.Enemy, prefab.layer);
            var health = prefab.GetComponent<Health>();
            Assert.IsNotNull(health);
            Assert.AreEqual(Team.Enemy, health.team);
            Assert.IsNotNull(prefab.GetComponent<NavMeshAgent>());
            var perception = prefab.GetComponent<EnemyPerception>();
            Assert.IsNotNull(perception);
            Assert.IsNotNull(perception.eye, "eye");
            Assert.IsNotNull(prefab.GetComponent<EnemyMotor>());
            Assert.IsNotNull(prefab.GetComponent<EnemyAttack>());
            Assert.IsNotNull(prefab.GetComponent<EnemyBrain>());
            Assert.IsNotNull(prefab.GetComponent<Collider>());
        }

        [Test]
        public void CreateScorer_MatchesArchetype()
        {
            Assert.IsInstanceOf<VanguardScorer>(EnemyBrain.CreateScorer(EnemyArchetype.Vanguard));
            Assert.IsInstanceOf<ShooterScorer>(EnemyBrain.CreateScorer(EnemyArchetype.Shooter));
            Assert.IsInstanceOf<FlankerScorer>(EnemyBrain.CreateScorer(EnemyArchetype.Flanker));
        }
    }
}
