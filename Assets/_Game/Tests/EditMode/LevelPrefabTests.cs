using System.Linq;
using NUnit.Framework;
using Razef.Core;
using Razef.Editor;
using Razef.Levels;
using UnityEditor;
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

        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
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

        static readonly string[] RoomWalls = { "Wall_S", "Wall_W", "Wall_E", "Wall_N_L", "Wall_N_R", "Wall_Corridor_L", "Wall_Corridor_R" };

        /// <summary>Line of sight, projectiles and melee only stop at the Obstacle layer, so the room walls must stay
        /// there even when art replaces their look.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void RoomColliders_StayOnTheirLayers(int n)
        {
            var geometry = RootOf(n).transform.Find("Geometry");
            foreach (var name in new[] { "Floor", "Corridor" }.Concat(RoomWalls))
            {
                var t = geometry.Find(name);
                Assert.IsNotNull(t, $"level {n} {name}");
                Assert.IsNotNull(t.GetComponent<Collider>(), $"level {n} {name} collider");
                if (RoomWalls.Contains(name)) Assert.AreEqual(Layers.Obstacle, t.gameObject.layer, $"level {n} {name} layer");
            }
        }

        /// <summary>Art lives in Prefabs/Levels/Dressing, which the level builder never writes: the builder nests it and
        /// hides the greybox it replaces, so rebuilding a level keeps the art.</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void Dressing_IsNested_AndHidesGreybox(int n)
        {
            var root = RootOf(n);
            var dressing = AssetDatabase.LoadAssetAtPath<GameObject>(LevelPrefabBuilder.DressingPath(root.name));
            Assert.IsNotNull(dressing, $"level {n} dressing prefab");

            var nested = root.transform.Find("Dressing");
            Assert.IsNotNull(nested, $"level {n} Dressing child");
            Assert.AreSame(dressing, PrefabUtility.GetCorrespondingObjectFromSource(nested.gameObject), $"level {n} nests its dressing");
            foreach (var r in root.transform.Find("Geometry").GetComponentsInChildren<Renderer>(true))
                Assert.IsFalse(r.enabled, $"level {n} greybox {r.name} hidden");
        }

        /// <summary>The NavMesh is baked at runtime from physics colliders; in a player build it can't read a mesh that
        /// isn't Read/Write enabled ("Source mesh … does not allow read access").</summary>
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
        public void Dressing_MeshCollidersAreReadable(int n)
        {
            foreach (var c in RootOf(n).GetComponentsInChildren<MeshCollider>(true))
                Assert.IsTrue(c.sharedMesh == null || c.sharedMesh.isReadable, $"level {n}: {c.name} uses unreadable {c.sharedMesh?.name}");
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

        [TestCase(1)] [TestCase(2)] [TestCase(3)] [TestCase(4)] [TestCase(5)] [TestCase(6)]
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
