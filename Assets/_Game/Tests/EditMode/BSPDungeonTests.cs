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

        [TestCase(101)]
        [TestCase(202)]
        [TestCase(303)]
        [TestCase(404)]
        [TestCase(505)]
        public void Layout_PlacesTelegraphedTrapsAcrossEveryCorridor_AndVariesTrapTypes(int seed)
        {
            var layout = new BSPDungeonLayout();
            Assert.IsTrue(layout.Generate(seed));

            Assert.GreaterOrEqual(layout.TrapPlacements.Count, layout.CorridorPaths.Count);
            Assert.IsTrue(layout.CorridorPaths.Skip(1).All(path => path.Any(cell =>
                layout.TrapPlacements.Any(trap => trap.cell == cell))), "all corridors after the safe-room approach have a trap");
            Assert.IsFalse(layout.CorridorPaths[0].Any(cell =>
                layout.TrapPlacements.Any(trap => trap.cell == cell)), "the first corridor stays clear");
            Assert.IsTrue(layout.TrapPlacements.All(trap =>
                    layout.Grid[trap.cell.x, trap.cell.y] == TileType.Corridor
                    || layout.Grid[trap.cell.x, trap.cell.y] == TileType.Floor),
                "traps are placed in corridors or safe arena floor cells");
            var bossRoom = layout.Rooms.Single(room => room.levelIndex == 6);
            Assert.IsTrue(layout.TrapPlacements.Any(trap => bossRoom.Contains(trap.cell)),
                "the large boss arena also receives PCG traps");
            Assert.IsFalse(layout.TrapPlacements
                    .Where(trap => bossRoom.Contains(trap.cell))
                    .Any(trap => trap.cell == bossRoom.altarCell
                        || trap.cell == bossRoom.playerSpawnCell
                        || bossRoom.enemySpawnCells.Contains(trap.cell)
                        || bossRoom.obstacles.Any(obstacle => obstacle.cell == trap.cell)),
                "arena traps stay off the boss, player, enemy and obstacle anchors");
            Assert.IsTrue(layout.TrapPlacements.All(trap =>
                    Mathf.Abs(trap.forward.x) + Mathf.Abs(trap.forward.y) == 1),
                "each trap has a valid corridor or arena orientation");
            Assert.AreEqual(layout.TrapPlacements.Count, layout.TrapPlacements.Select(trap => trap.cell).Distinct().Count(),
                "trap triggers do not overlap the same grid cell");
            Assert.IsTrue(layout.TrapPlacements.Select(trap => trap.kind).Distinct().Count() >= 3,
                "the generated dungeon uses several AurynSky trap variants");

            var sameSeed = new BSPDungeonLayout();
            Assert.IsTrue(sameSeed.Generate(seed));
            CollectionAssert.AreEqual(
                layout.TrapPlacements.Select(trap => (trap.cell, trap.kind)).ToArray(),
                sameSeed.TrapPlacements.Select(trap => (trap.cell, trap.kind)).ToArray(),
                "trap positions and types are deterministic for the same seed");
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

            var traps = gen.GetComponentsInChildren<DungeonTrap>(true);
            Assert.AreEqual(gen.Layout.TrapPlacements.Count, traps.Length, "every generated corridor trap placement has a runtime trigger");
            Assert.GreaterOrEqual(traps.Select(trap => trap.Kind).Distinct().Count(), 3, "all trap types are represented");
            foreach (var trap in traps)
            {
                var trigger = trap.GetComponent<BoxCollider>();
                Assert.IsTrue(trigger.isTrigger, "trap trigger does not block movement");
                Assert.IsTrue(trap.GetComponent<Rigidbody>().isKinematic, "trap trigger has no physical push");
                Assert.IsFalse(trap.transform.Find("ActiveVisual").gameObject.activeSelf, "trap art is hidden until triggered");
                Assert.IsNull(trap.transform.Find("WarningPlate"), "no visible floor marker gives away a trap");
                Assert.IsTrue(trap.transform.Find("TrapWarning").GetComponent<Light>().intensity == 0f,
                    "the warning light remains off before a player enters");
                Assert.IsTrue(trap.transform.Find("ActiveVisual").GetComponentsInChildren<Renderer>(true)
                    .All(renderer => renderer.sharedMaterials.Length > 0
                        && renderer.sharedMaterials.All(material => material != null)),
                    "trap visuals use their authored AurynSky materials");
                Assert.IsTrue(trap.GetComponentsInChildren<Collider>(true)
                    .Where(collider => collider != trigger)
                    .All(collider => !collider.enabled), "trap art colliders are disabled");
            }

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

