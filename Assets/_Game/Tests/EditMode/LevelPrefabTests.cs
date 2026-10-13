using System.Linq;
using NUnit.Framework;
using Razef.Levels;
using UnityEngine;
using UnityEngine.AI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class LevelPrefabTests
    {
        GameObject instance;

        [TearDown]
        public void TearDown()
        {
            if (instance == null) return;
            var root = instance.GetComponent<LevelRoot>();
            if (root != null && root.navSurface != null) root.navSurface.RemoveData();
            Object.DestroyImmediate(instance);
        }

        static LevelRoot RootOf(int n)
        {
            var def = LoadLevel(n);
            Assert.IsNotNull(def.prefab, $"level {n} prefab");
            var root = def.prefab.GetComponent<LevelRoot>();
            Assert.IsNotNull(root, $"level {n} LevelRoot");
            return root;
        }

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void Prefab_IsComplete(int n)
        {
            var root = RootOf(n);
            Assert.IsNotNull(root.playerSpawn, "playerSpawn");
            Assert.IsNotNull(root.exitDoor, "exitDoor");
            Assert.IsNotNull(root.altar, "altar");
            Assert.IsNotNull(root.altarPoint, "altarPoint");
            Assert.IsNotNull(root.navSurface, "navSurface");
            Assert.GreaterOrEqual(root.enemySpawns.Length, LoadLevel(n).TotalEnemies, "enemySpawns");
            if (n > 0) Assert.GreaterOrEqual(root.patrolPoints.Length, 4, "patrolPoints");
            Assert.AreEqual(n == 0, root.exitDoor.startOpen, "only the Safe Room door starts open");
        }

        [Test]
        public void ShooterLevels_HaveEnoughCover()
        {
            for (int n = 1; n <= 5; n++)
            {
                int shooters = LoadLevel(n).enemies.Where(e => e.enemy.IsRanged).Sum(e => e.count);
                var covers = RootOf(n).GetComponentsInChildren<CoverPoint>(true);
                Assert.GreaterOrEqual(covers.Length, Mathf.Max(4, 2 * shooters), $"level {n}");
            }
        }

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)]
        public void NavMesh_ConnectsPlayerSpawnToEnemySpawnsAndDoor(int n)
        {
            instance = Object.Instantiate(LoadLevel(n).prefab);
            var root = instance.GetComponent<LevelRoot>();
            root.BuildNavMesh();

            Assert.IsTrue(NavMesh.SamplePosition(root.playerSpawn.position, out var start, 1f, NavMesh.AllAreas), "player spawn on navmesh");
            var targets = root.enemySpawns.Select(t => t.position)
                .Concat(new[] { root.exitDoor.transform.position + Vector3.back * 1.5f })
                .Concat(root.patrolPoints.Select(t => t.position));
            foreach (var p in targets)
            {
                Assert.IsTrue(NavMesh.SamplePosition(p, out var hit, 1f, NavMesh.AllAreas), $"{p} on navmesh");
                var path = new NavMeshPath();
                NavMesh.CalculatePath(start.position, hit.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"path to {p}");
            }
        }
    }
}
