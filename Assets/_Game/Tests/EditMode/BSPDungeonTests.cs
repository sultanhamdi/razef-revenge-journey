using System.Linq;
using NUnit.Framework;
using Razef.Core;
using Razef.DebugTools;
using Razef.Levels;
using Razef.PCG;
using UnityEngine;
using UnityEngine.AI;

namespace Razef.Tests
{
    public class BSPDungeonTests
    {
        GameObject generatorGo;

        [TearDown]
        public void TearDown()
        {
            if (generatorGo == null) return;
            var gen = generatorGo.GetComponent<DungeonGenerator>();
            if (gen != null) gen.ClearDungeon();
            Object.DestroyImmediate(generatorGo);
        }

        [TestCase(101)]
        [TestCase(202)]
        [TestCase(303)]
        [TestCase(404)]
        [TestCase(505)]
        [TestCase(12345)]
        public void Layout_GeneratesValidConnected7RoomDungeon(int seed)
        {
            var layout = new BSPDungeonLayout();
            Assert.IsTrue(layout.Generate(seed), $"seed {seed} should generate a valid dungeon");
            Assert.AreEqual(7, layout.Rooms.Count);
            Assert.IsTrue(layout.HasPathToGoal());
            Assert.IsTrue(layout.ValidateDungeon());

            for (int i = 0; i < 7; i++)
            {
                var room = layout.Rooms[i];
                Assert.AreEqual(i, room.levelIndex);
                if (i == 0)
                {
                    Assert.IsEmpty(room.obstacles, "Safe Room has no interior obstacles");
                    Assert.IsTrue(room.doorways.Any(d => !d.isEntrance), "Safe Room has an exit doorway");
                }
                else
                {
                    Assert.IsTrue(room.doorways.Any(d => d.isEntrance), $"Room {i} has an entrance doorway");
                    if (i < 6) Assert.IsTrue(room.doorways.Any(d => !d.isEntrance), $"Room {i} has an exit doorway");
                    Assert.Greater(room.obstacles.Count, 0, $"Room {i} has procedural obstacles");
                    Assert.GreaterOrEqual(room.patrolCells.Count, 4, $"Room {i} has patrol points");
                }
                Assert.LessOrEqual(room.width, layout.Settings.maxRoomSize, $"Room {i} width compact");
                Assert.LessOrEqual(room.height, layout.Settings.maxRoomSize, $"Room {i} height compact");
            }
        }

        [Test]
        public void Layout_IsDeterministicForSameSeed_AndVariesForDifferentSeeds()
        {
            var a = new BSPDungeonLayout();
            var b = new BSPDungeonLayout();
            var c = new BSPDungeonLayout();

            Assert.IsTrue(a.Generate(12345));
            Assert.IsTrue(b.Generate(12345));
            Assert.IsTrue(c.Generate(99999));

            for (int i = 0; i < 7; i++)
            {
                Assert.AreEqual(a.Rooms[i].Center, b.Rooms[i].Center, $"room {i} center matches for same seed");
                Assert.AreEqual(a.Rooms[i].width, b.Rooms[i].width);
                Assert.AreEqual(a.Rooms[i].height, b.Rooms[i].height);
            }

            bool anyDifference = Enumerable.Range(0, 7).Any(i => a.Rooms[i].Center != c.Rooms[i].Center);
            Assert.IsTrue(anyDifference, "different seeds should produce different room layouts");
        }

        [Test]
        public void Layout_DeadEndsStayShortAndDoNotBypassRooms()
        {
            var settings = new BSPDungeonSettings { deadEndChance = 1f, minDeadEndLength = 2, maxDeadEndLength = 4 };
            var layout = new BSPDungeonLayout(settings);
            Assert.IsTrue(layout.Generate(777));
            Assert.IsTrue(layout.ValidateDungeon(), "dead-ends must not create bypasses around locked rooms");
        }

        [Test]
        public void Generator_Builds3DDungeon_WithUnifiedNavMeshAndDoors()
        {
            var config = TestData.LoadConfig();
            Assert.IsNotNull(config.dungeonTheme, "GameConfig.dungeonTheme must be built");

            generatorGo = new GameObject("TestDungeonGenerator");
            var gen = generatorGo.AddComponent<DungeonGenerator>();
            gen.randomSeed = false;
            gen.seed = 12345;

            Assert.IsTrue(gen.GenerateDungeon(config.dungeonTheme, 12345));
            Assert.AreEqual(7, gen.RoomRoots.Count);

            // Verify every room's anchors and NavMesh connectivity from Safe Room to Boss Room.
            var startPos = gen.RoomRoots[0].playerSpawn.position;
            Assert.IsTrue(NavMesh.SamplePosition(startPos, out var startHit, 2f, NavMesh.AllAreas), "Safe Room spawn on NavMesh");

            for (int i = 0; i < 7; i++)
            {
                var room = gen.RoomRoots[i];
                Assert.IsNotNull(room.altar, $"room {i} altar");
                Assert.IsNotNull(room.exitDoor, $"room {i} exitDoor");

                Assert.IsTrue(NavMesh.SamplePosition(room.altarPoint.position, out var altarHit, 2f, NavMesh.AllAreas), $"room {i} altar on NavMesh");
                var path = new NavMeshPath();
                NavMesh.CalculatePath(startHit.position, altarHit.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"NavMesh path from Safe Room to Room {i}");
            }

            // Verify no visible Unity primitives in generated 3D dungeon.
            foreach (var mf in generatorGo.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                var r = mf.GetComponent<Renderer>();
                if (r != null && r.enabled)
                    Assert.AreNotEqual("Library/unity default resources", UnityEditor.AssetDatabase.GetAssetPath(mf.sharedMesh),
                        $"Visible primitive found: {mf.name}");
            }
        }

        [Test]
        public void MinimapDebugView_RendersLayoutAndTogglesWithF1()
        {
            var layout = new BSPDungeonLayout();
            Assert.IsTrue(layout.Generate(12345));

            generatorGo = new GameObject("TestMinimap");
            var view = generatorGo.AddComponent<DungeonMinimapDebugView>();
            AIDebugMode.Set(false);
            view.Bind(null);
            view.RefreshFromLayout(layout);

            Assert.IsNotNull(view.MapTexture);
            Assert.AreEqual(layout.Settings.mapWidth, view.MapTexture.width);
            Assert.AreEqual(layout.Settings.mapHeight, view.MapTexture.height);
            Assert.IsFalse(view.IsVisible);

            AIDebugMode.Set(true);
            Assert.IsTrue(view.IsVisible);

            AIDebugMode.Set(false);
            Assert.IsFalse(view.IsVisible);
        }
    }
}

