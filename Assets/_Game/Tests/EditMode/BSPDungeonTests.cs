using System.Linq;
using NUnit.Framework;
using Razef.Combat;
using Razef.Core;
using Razef.DebugTools;
using Razef.Levels;
using Razef.PCG;
using Razef.Player;
using Unity.AI.Navigation;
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

        [Test]
        public void GateCellsStayStraightAndHaveSolidJambs()
        {
            var layout = new BSPDungeonLayout();
            for (int seed = -125; seed < 125; seed++)
            {
                Assert.IsTrue(layout.Generate(seed), $"seed {seed}");
                Assert.AreEqual(12, layout.Grid.Cast<TileType>().Count(t => t == TileType.Doorway));
                foreach (var room in layout.Rooms)
                foreach (var door in room.doorways)
                {
                    var c = door.cell;
                    var d = door.outwardDirection;
                    var side = new Vector2Int(-d.y, d.x);
                    Assert.IsTrue(room.Contains(c - d));
                    Assert.AreEqual(TileType.Corridor, layout.Grid[c.x + d.x, c.y + d.y]);
                    Assert.AreEqual(TileType.Wall, layout.Grid[c.x + side.x, c.y + side.y]);
                    Assert.AreEqual(TileType.Wall, layout.Grid[c.x - side.x, c.y - side.y]);
                }
            }
        }

        [Test]
        public void GuideTargetsExitThenFollowsBendsIntoTheNextRoom()
        {
            var points = new System.Collections.Generic.List<Vector3>
            {
                Vector3.zero, Vector3.forward * 4, new Vector3(4, 0, 4), new Vector3(8, 0, 4)
            };
            Assert.AreEqual(points[0], UI.ExitGuide.Target(points, Vector3.back * 8));
            Assert.AreEqual(points[1], UI.ExitGuide.Target(points, Vector3.forward));
            Assert.AreEqual(points[2], UI.ExitGuide.Target(points, Vector3.forward * 4));
            Assert.AreEqual(points[3], UI.ExitGuide.Target(points, new Vector3(6, 1, 4)));
        }

        [TestCase(12345)]
        [TestCase(804)]
        [TestCase(-52)]
        public void OpenGatesHavePlayerClearanceAndFurnitureFacesTheRoom(int seed)
        {
            generatorGo = new GameObject("TestDungeonGenerator");
            var gen = generatorGo.AddComponent<DungeonGenerator>();
            Assert.IsTrue(gen.GenerateDungeon(TestData.LoadConfig().dungeonTheme, seed));
            var root = gen.transform.Find("GeneratedDungeon");
            foreach (var door in gen.RoomRoots.SelectMany(room => room.doors))
                door.ConfigurePanel(door.panel, opened: true);
            Physics.SyncTransforms();
            // Opening the panels must restore connectivity without another runtime bake.
            var route = new NavMeshPath();
            Assert.IsTrue(NavMesh.CalculatePath(gen.RoomRoots[0].playerSpawn.position,
                gen.RoomRoots[6].playerSpawn.position, NavMesh.AllAreas, route));
            Assert.AreEqual(NavMeshPathStatus.PathComplete, route.status);
            foreach (var door in gen.RoomRoots.SelectMany(room => room.doors))
            {
                var t = door.transform;
                var blockers = Physics.OverlapBox(t.position + Vector3.up, new Vector3(0.65f, 0.98f, 4f),
                    t.rotation, Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore);
                Assert.IsEmpty(blockers, $"seed {seed}, {t.parent.name}/{door.name}: {string.Join(", ", blockers.Select(c => c.name))}");
            }

            foreach (Transform torch in root.Find("WallTorches"))
            {
                var point = torch.position - 0.2f * torch.forward;
                int x = Mathf.FloorToInt(point.x / gen.settings.tileSize);
                int y = Mathf.FloorToInt(point.z / gen.settings.tileSize);
                Assert.AreEqual(TileType.Wall, gen.Layout.Grid[x, y]);
            }

            var props = root.Find("DungeonDressing").Cast<Transform>().Where(t => t.name.StartsWith("Cupboard")
                || t.name.StartsWith("Shelf_") || t.name.StartsWith("Table_") || t.name.StartsWith("Chair_")).ToList();
            Assert.IsNotEmpty(props);
            foreach (var prop in props)
            {
                var b = prop.GetComponents<BoxCollider>().Single(c => c.enabled).bounds;
                var back = b.center - prop.right * Mathf.Abs(Vector3.Dot(b.extents, prop.right));
                var wall = back - prop.right * 0.12f;
                Assert.AreEqual(TileType.Wall, gen.Layout.Grid[Mathf.FloorToInt(wall.x / gen.settings.tileSize),
                    Mathf.FloorToInt(wall.z / gen.settings.tileSize)], $"{prop.name} back {back:F3}, facing {prop.right}");
                if (!prop.name.StartsWith("Shelf_")) Assert.AreEqual(0f, b.min.y, 0.002f, prop.name);
            }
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
                if (i < 6)
                {
                    Assert.LessOrEqual(room.width, layout.Settings.maxRoomSize, $"Room {i} width compact");
                    Assert.LessOrEqual(room.height, layout.Settings.maxRoomSize, $"Room {i} height compact");
                }
            }

            var bossRoom = layout.Rooms.Single(room => room.levelIndex == 6);
            Assert.AreEqual(9, bossRoom.width);
            Assert.AreEqual(9, bossRoom.height);
        }

        [TestCase(101)]
        [TestCase(202)]
        [TestCase(303)]
        [TestCase(404)]
        [TestCase(505)]
        [TestCase(12345)]
        public void AllCombatRoomPatrolCells_AreWalkableAndNotObstacles(int seed)
        {
            var layout = new BSPDungeonLayout();
            Assert.IsTrue(layout.Generate(seed));
            foreach (var room in layout.Rooms.Where(r => r.levelIndex > 0))
            {
                Assert.GreaterOrEqual(room.patrolCells.Count, 4, $"Room {room.levelIndex} seed {seed} needs >= 4 patrol points");
                foreach (var p in room.patrolCells)
                {
                    Assert.IsTrue(layout.IsWalkable(p.x, p.y),
                        $"Room {room.levelIndex} seed {seed}: patrol cell {p} must be walkable (got {layout.Grid[p.x, p.y]})");
                    Assert.IsFalse(room.obstacles.Any(o => o.cell == p),
                        $"Room {room.levelIndex} seed {seed}: patrol cell {p} overlaps an obstacle");
                }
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
        [TestCase(42)]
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
            foreach (var room in layout.Rooms.Where(room => room.levelIndex > 0))
                Assert.IsTrue(layout.TrapPlacements.Any(trap => room.Contains(trap.cell)),
                    $"combat room {room.levelIndex} receives its own PCG traps");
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

        /// <summary>The dungeon is built at runtime, and a player build can neither cook a collider nor bake the NavMesh from
        /// an unreadable mesh (the Editor can, so it only breaks in the build).</summary>
        [Test]
        public void Generator_MeshCollidersAreReadable_SoTheyWorkInABuild()
        {
            generatorGo = new GameObject("TestDungeonGenerator");
            var gen = generatorGo.AddComponent<DungeonGenerator>();
            gen.randomSeed = false;
            Assert.IsTrue(gen.GenerateDungeon(TestData.LoadConfig().dungeonTheme, 12345));
            var unreadable = generatorGo.GetComponentsInChildren<MeshCollider>(true)
                .Where(c => c.sharedMesh != null && !c.sharedMesh.isReadable)
                .Select(c => c.sharedMesh.name).Distinct();
            CollectionAssert.IsEmpty(unreadable);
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

            for (int roomIndex = 0; roomIndex < gen.Layout.Rooms.Count; roomIndex++)
            {
                var roomData = gen.Layout.Rooms[roomIndex];
                var obstacles = gen.RoomRoots[roomIndex].transform.Find("Obstacles")
                    .Cast<Transform>().ToArray();
                Assert.AreEqual(roomData.obstacles.Count, obstacles.Length);
                for (int obstacleIndex = 0; obstacleIndex < obstacles.Length; obstacleIndex++)
                {
                    var obstacle = obstacles[obstacleIndex];
                    var placement = roomData.obstacles[obstacleIndex];
                    if (roomData.levelIndex == 6)
                    {
                        Assert.AreEqual(1, placement.pillarColumns * placement.pillarRows,
                            "boss arena columns are single, never stacked");
                        var infernoColumn = obstacle.Find("ColumnBig_001");
                        Assert.IsNotNull(infernoColumn, "boss arena uses the Inferno ColumnBig asset");
                        Assert.AreEqual(12f, obstacle.GetComponent<BoxCollider>().size.y, 0.01f,
                            "Inferno columns reach the full dungeon wall height");
                        continue;
                    }
                    Assert.IsTrue(obstacle.name.EndsWith(ObstacleKind.StonePillar.ToString()),
                        "every gameplay obstacle uses the Pillar_B visual");
                    var box = obstacle.GetComponent<BoxCollider>();
                    float jumpClearanceHeight = PlayerController.JumpHeight + PlayerController.MaxAirJumps * PlayerController.AirJumpHeight + 0.8f;
                    Assert.AreEqual(jumpClearanceHeight, box.size.y, 1e-4f,
                        "the pillar collision is taller than the player's maximum double jump");
                    var pillars = obstacle.Cast<Transform>().Where(child => child.name.StartsWith("Pillar_")).ToArray();
                    Assert.AreEqual(placement.pillarColumns * placement.pillarRows, pillars.Length,
                        "the obstacle visual is an arrangement of individual, non-stacked pillars");
                    foreach (var pillar in pillars)
                    {
                        var renderer = pillar.GetComponentInChildren<Renderer>(true);
                        Assert.IsNotNull(renderer);
                        Assert.AreEqual(jumpClearanceHeight, renderer.bounds.size.y, 0.01f);
                    }
                }
            }

            var geometry = gen.transform.Find("GeneratedDungeon/Geometry");
            Assert.IsNotNull(geometry);
            int floorTileCount = gen.Layout.Grid.Cast<TileType>().Count(tile => tile != TileType.Wall);
            Assert.AreEqual(floorTileCount, geometry.Cast<Transform>().Count(child => child.name.StartsWith("Ceiling_")),
                "every dungeon floor cell has an overhead roof tile");
            Assert.AreEqual(floorTileCount, geometry.Cast<Transform>().Count(child => child.name.StartsWith("RoofSlab_")),
                "a solid overlapping roof slab seals every dungeon floor cell against light leaks");
            var roofCollider = geometry.Find("RoofCollider");
            Assert.IsNotNull(roofCollider);
            Assert.AreEqual(1, roofCollider.GetComponent<NavMeshModifier>().area,
                "the solid roof collider is excluded from walkable NavMesh areas");
            int minFloorX = gen.settings.mapWidth;
            int maxFloorX = -1;
            int minFloorY = gen.settings.mapHeight;
            int maxFloorY = -1;
            Vector2Int firstFloorCell = new Vector2Int(-1, -1);
            for (int x = 0; x < gen.settings.mapWidth; x++)
            {
                for (int y = 0; y < gen.settings.mapHeight; y++)
                {
                    if (gen.Layout.Grid[x, y] == TileType.Wall) continue;
                    if (firstFloorCell.x < 0) firstFloorCell = new Vector2Int(x, y);
                    minFloorX = Mathf.Min(minFloorX, x);
                    maxFloorX = Mathf.Max(maxFloorX, x);
                    minFloorY = Mathf.Min(minFloorY, y);
                    maxFloorY = Mathf.Max(maxFloorY, y);
                }
            }
            var firstFloorCeiling = geometry.Find($"Ceiling_{firstFloorCell.x}_{firstFloorCell.y}");
            var expectedCeilingPosition = new Vector3(
                firstFloorCell.x * gen.settings.tileSize, 11.89f, firstFloorCell.y * gen.settings.tileSize);
            Assert.IsNotNull(firstFloorCeiling, "the first floor cell has a ceiling tile");
            Assert.Less((firstFloorCeiling.position - expectedCeilingPosition).magnitude, 0.001f,
                "the first underside roof tile stays aligned over its matching floor cell");
            var roofSize = roofCollider.GetComponent<BoxCollider>().size;
            Assert.AreEqual((maxFloorX - minFloorX + 1) * gen.settings.tileSize, roofSize.x,
                "the roof collision spans the complete generated dungeon width");
            Assert.AreEqual((maxFloorY - minFloorY + 1) * gen.settings.tileSize, roofSize.z,
                "the roof collision spans the complete generated dungeon depth");
            var wallColliders = geometry.GetComponentsInChildren<BoxCollider>(true)
                .Where(collider => collider.name.EndsWith("_Col") && collider.name.StartsWith("Wall_"))
                .ToArray();
            Assert.IsNotEmpty(wallColliders);
            Assert.IsTrue(wallColliders.All(collider => Mathf.Approximately(collider.size.y, 12f)),
                "wall collision covers all three stacked tiers");
            Assert.AreEqual(wallColliders.Length,
                geometry.GetComponentsInChildren<Transform>(true).Count(child => child.name.EndsWith("_Tier_3")),
                "every base wall segment has both additional visual tiers");
            int expectedSidePillars = gen.Layout.Rooms.Sum(room =>
                Enumerable.Range(0, 4).Count(side => !HasDoorwayOnSide(room, side)));
            Assert.AreEqual(expectedSidePillars, gen.GetComponentsInChildren<Transform>(true).Count(child =>
                    child.name.StartsWith("WallPillar_Side_") && !child.name.Contains("_Tier_")),
                "room walls with an arch opening do not also get a midpoint pillar");
            foreach (var roomRoot in gen.RoomRoots)
            {
                var room = gen.Layout.Rooms.Single(item => item.levelIndex == roomRoot.levelIndex);
                for (int side = 0; side < 4; side++)
                {
                    var pillar = roomRoot.transform.Find($"WallPillar_Side_{side}");
                    if (HasDoorwayOnSide(room, side))
                    {
                        Assert.IsNull(pillar, $"room {room.levelIndex} side {side} has an arch and no midpoint pillar");
                        continue;
                    }
                    Assert.IsNotNull(pillar, $"room {room.levelIndex} wall side {side} pillar");
                    var collider = pillar.GetComponent<BoxCollider>();
                    Assert.IsNotNull(collider, "wall pillar blocks movement");
                    Assert.AreEqual(Layers.Obstacle, pillar.gameObject.layer);

                    float expectedCenter = side < 2
                        ? (room.x + room.width * 0.5f) * gen.settings.tileSize
                        : (room.y + room.height * 0.5f) * gen.settings.tileSize;
                    Assert.AreEqual(expectedCenter, side < 2 ? pillar.position.x : pillar.position.z, 0.01f,
                        $"room {room.levelIndex} side {side} pillar is centered along its wall");
                }
            }
            Assert.Greater(gen.GetComponentsInChildren<Transform>(true).Count(child =>
                    child.name.StartsWith("Candles_01")),
                0, "floor candles are scattered through the dungeon");
            var wallLights = gen.transform.Find("GeneratedDungeon/WallTorches").GetComponentsInChildren<Light>(true)
                .Where(light => light.name == "TorchLight")
                .ToArray();
            Assert.IsTrue(wallLights.All(light => Mathf.Abs(light.transform.parent.position.y - 4.2f) < 0.01f),
                "wall torches are placed consistently at one wall height");
            Assert.AreEqual(7 * 4 * 2, gen.transform.Find("GeneratedDungeon/WallTorches")
                .Cast<Transform>().Count(), "each room has two centered fixtures on each wall");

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
                var altarCollider = room.altar.GetComponent<BoxCollider>();
                Assert.IsNotNull(altarCollider, $"room {i} grimoire table has a physical collider");
                Assert.IsFalse(altarCollider.isTrigger, $"room {i} grimoire blocks the player physically");
                Assert.IsFalse(altarCollider.enabled, $"room {i} grimoire collider is disabled while its model is hidden");
                Assert.AreEqual(Layers.Obstacle, room.altar.gameObject.layer, $"room {i} altar collision layer");
                room.altar.SetAvailable(true);
                Assert.IsTrue(altarCollider.enabled, $"room {i} available grimoire has a collider");
                room.altar.SetAvailable(false);
                Assert.IsFalse(altarCollider.enabled, $"room {i} hidden grimoire no longer blocks movement");
                foreach (var door in room.doors)
                {
                    Assert.IsFalse(door.IsOpen, $"room {i} gates start closed until progression opens them");
                    Assert.AreEqual(12f, door.panel.GetComponent<BoxCollider>().size.y,
                        "the level gate matches the three-tier walls");
                    Assert.AreEqual(6f, door.panel.localPosition.y, 0.01f,
                        "the closed panel keeps its full wall-height starting position");
                    var arch = door.transform.Find("Arch");
                    Assert.IsNotNull(arch);
                    Assert.Less(arch.localPosition.magnitude, 0.001f,
                        "the arch is centered in the doorway, not inside the wall");
                    Assert.AreEqual(12f, arch.localScale.y * 3.46f, 0.02f,
                        "the arch reaches the height of the gate");
                    var archCollider = arch.GetComponentInChildren<MeshCollider>(true);
                    Assert.IsNotNull(archCollider, "the decorative arch has a physical mesh collider");
                    Assert.IsTrue(archCollider.enabled && !archCollider.isTrigger);
                    Assert.AreEqual(Layers.Obstacle, archCollider.gameObject.layer);
                }

            }

            // Closed gates carve the NavMesh, so the route is measured the way the player walks it: with every gate open.
            foreach (var obstacle in gen.GetComponentsInChildren<NavMeshObstacle>(true)) obstacle.enabled = false;
            gen.UnifiedNavSurface.BuildNavMesh();
            for (int i = 0; i < 7; i++)
            {
                var room = gen.RoomRoots[i];
                // The final arena has no MathGate: the inferno well stands on its altar point, so its spawn is the goal.
                var goal = room.levelIndex == GameFlow.FinalLevel ? room.playerSpawn : room.altarPoint;
                Assert.IsTrue(NavMesh.SamplePosition(goal.position, out var altarHit, 2f, NavMesh.AllAreas), $"room {i} {goal.name} on NavMesh");
                var path = new NavMeshPath();
                NavMesh.CalculatePath(startHit.position, altarHit.position, NavMesh.AllAreas, path);
                Assert.AreEqual(NavMeshPathStatus.PathComplete, path.status, $"NavMesh path from Safe Room to Room {i}");
            }

            var dressing = gen.transform.Find("GeneratedDungeon/DungeonDressing");
            var candleRoots = dressing.Cast<Transform>()
                .Where(child => child.name.StartsWith("Candles_"))
                .ToArray();
            int floorCandles = candleRoots.Length;
            int floorCells = gen.Layout.Grid.Cast<TileType>()
                .Count(tile => tile == TileType.Corridor || tile == TileType.Floor);
            float candleCoverage = (float)floorCandles / floorCells;
            Assert.That(candleCoverage, Is.InRange(0.30f, 0.40f),
                "grouped floor candles cover 30–40 percent of floor cells");
            CollectionAssert.IsSubsetOf(candleRoots.Select(child => child.name.Split('(')[0]).Distinct(),
                new[] { "Candles_01", "Candles_02", "Candles_03" });
            Assert.AreEqual(3, candleRoots.Select(child => child.name.Split('(')[0]).Distinct().Count(),
                "only grouped candle prefabs are used");
            Assert.IsTrue(candleRoots.All(child => child.GetComponentsInChildren<Collider>(true)
                .All(collider => !collider.enabled)), "candles remain pass-through");
            var candleLights = candleRoots.SelectMany(child => child.GetComponentsInChildren<Light>(true)).ToArray();
            Assert.IsNotEmpty(candleLights);
            Assert.IsTrue(candleLights.All(light => light.intensity >= 0.32f && light.intensity <= 0.52f),
                "candle light is soft and restrained");
            Assert.IsTrue(candleLights.All(light =>
            {
                var color = light.color;
                var minComponent = Mathf.Min(color.r, Mathf.Min(color.g, color.b));
                bool green = color.g > color.r && color.g > color.b;
                return color.maxColorComponent - minComponent < 0.4f && !green;
            }), "candle hues are muted rather than strongly saturated");

            var decorationRoots = dressing.Cast<Transform>()
                .Where(child => !child.name.StartsWith("Candles_")
                    && !child.name.StartsWith("InfernoGrass_"))
                .ToArray();
            foreach (var decoration in decorationRoots)
            {
                var collider = decoration.GetComponent<Collider>();
                Assert.IsNotNull(collider, $"{decoration.name} has a physical collider");
                Assert.IsFalse(collider.isTrigger, $"{decoration.name} blocks movement");
                Assert.AreEqual(Layers.Obstacle, decoration.gameObject.layer);
            }
            var decorationColliders = dressing.GetComponentsInChildren<BoxCollider>(true)
                .Where(collider => collider.enabled)
                .ToArray();
            for (int i = 0; i < decorationColliders.Length; i++)
                for (int j = i + 1; j < decorationColliders.Length; j++)
                {
                    if (decorationColliders[i].attachedRigidbody != null
                        && decorationColliders[i].attachedRigidbody == decorationColliders[j].attachedRigidbody)
                        continue;
                    Assert.IsFalse(decorationColliders[i].bounds.Intersects(decorationColliders[j].bounds),
                        $"{decorationColliders[i].name} does not overlap independent collider {decorationColliders[j].name}");
                }
            foreach (var decoration in decorationRoots.Where(child => child.GetComponent<Rigidbody>() != null))
            {
                Assert.IsNotNull(decoration.GetComponent<DungeonPhysicsProp>(),
                    $"{decoration.name} can be pushed or knocked over by combat");
                Assert.GreaterOrEqual(decoration.GetComponent<Rigidbody>().mass, 30f,
                    $"{decoration.name} resists light impacts");
            }
            foreach (var room in gen.Layout.Rooms.Where(room => room.levelIndex > 0 && room.levelIndex < 6))
            {
                var roomFurniture = decorationRoots.Where(child =>
                    room.Contains(new Vector2Int(
                        Mathf.FloorToInt(child.position.x / gen.settings.tileSize),
                        Mathf.FloorToInt(child.position.z / gen.settings.tileSize))))
                    .Where(child => child.GetComponent<Rigidbody>() != null)
                    .ToArray();
                Assert.GreaterOrEqual(roomFurniture.Length, 2,
                    $"combat room {room.levelIndex} receives movable perimeter furniture");
            }

            var bossArena = gen.RoomRoots.Single(room => room.levelIndex == 6).transform.Find("InfernoBossArena");
            Assert.IsNotNull(bossArena);
            Assert.IsNotNull(bossArena.Find("WellSmall_001(Clone)"));
            Assert.IsNotNull(bossArena.Find("TowerBig_001(Clone)"));
            Assert.AreEqual(3, bossArena.Cast<Transform>().Count(child => child.name.StartsWith("StairsMiddle_001")),
                "three stair sections surround the boss centerpiece");
            Assert.AreEqual(4, bossArena.Cast<Transform>().Count(child => child.name.StartsWith("Cliff_")),
                "a rocky outcrop marks each corner of the moat");
            Assert.AreEqual(2, bossArena.Cast<Transform>().Count(child => child.name.StartsWith("Bone_006")),
                "opposing Inferno bone horns flank the centerpiece");
            Assert.Greater(dressing.Cast<Transform>().Count(child => child.name.StartsWith("InfernoGrass_")),
                0, "boss-room candles sit in varied Inferno grass");
            var bossArenaColliders = bossArena.GetComponentsInChildren<Collider>(true)
                .Where(collider => collider.enabled && !collider.isTrigger)
                .ToArray();
            foreach (var trap in traps.Where(trap => bossArenaColliders.Any(collider =>
                         collider.bounds.Intersects(trap.GetComponent<BoxCollider>().bounds))))
                Assert.Fail($"{trap.name} overlaps a physical Inferno arena prop");
            foreach (var trap in traps)
            {
                var trigger = trap.GetComponent<BoxCollider>();
                Assert.IsFalse(decorationColliders.Any(collider => trigger.bounds.Intersects(collider.bounds)),
                    $"{trap.name} does not overlap furniture, wall decor, or other collidable decoration");
                Assert.IsFalse(gen.RoomRoots.SelectMany(room => room.transform.Find("Obstacles")
                        .GetComponentsInChildren<BoxCollider>(true))
                    .Any(collider => trigger.bounds.Intersects(collider.bounds)),
                    $"{trap.name} does not overlap a procedural obstacle");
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

            static bool HasDoorwayOnSide(DungeonRoom room, int side) =>
                room.doorways.Any(doorway => side == 0 && doorway.cell.y == room.y - 1
                    || side == 1 && doorway.cell.y == room.y + room.height
                    || side == 2 && doorway.cell.x == room.x - 1
                    || side == 3 && doorway.cell.x == room.x + room.width);
        }

        [Test]
        public void BraziersMatchThePillarsAndCycleFromTheirRoomColor()
        {
            generatorGo = new GameObject("BrazierTestDungeon");
            var gen = generatorGo.AddComponent<DungeonGenerator>();
            Assert.IsTrue(gen.GenerateDungeon(TestData.LoadConfig().dungeonTheme, 12345));
            Assert.IsEmpty(gen.RoomRoots[0].GetComponentsInChildren<PillarBrazier>());
            var colors = new[] { "FFC51E", "2FEE5B", "52CDFF", "B146FF", "DE0C20", "FF560A" };
            foreach (var room in gen.RoomRoots.Skip(1))
            {
                int level = room.levelIndex;
                for (int i = 0; i <= colors.Length; i++)
                {
                    var tint = PillarBrazier.ColorAt(level, PillarBrazier.SecondsPerColor * i);
                    Assert.AreEqual(colors[(level - 1 + i) % colors.Length], ColorUtility.ToHtmlStringRGB(tint));
                }

                foreach (Transform obstacle in room.transform.Find("Obstacles"))
                {
                    var brazier = obstacle.GetComponentsInChildren<PillarBrazier>().Single();
                    var support = level == 6 ? obstacle.Find("BrazierPedestal") : obstacle;
                    var bounds = support.GetComponent<BoxCollider>().bounds;
                    var basePoint = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                    Assert.Less(Vector3.Distance(basePoint, brazier.transform.position), 0.001f);
                    if (level == 6) Assert.Less(bounds.max.y, 1f);
                    var glow = brazier.GetComponentInChildren<Light>();
                    Assert.AreEqual(colors[level - 1], ColorUtility.ToHtmlStringRGB(glow.color));
                    var meshes = brazier.GetComponentsInChildren<MeshRenderer>();
                    var gem = meshes.Single(m => m.HasPropertyBlock());
                    var bowl = meshes.Single(m => !m.HasPropertyBlock());
                    Assert.AreEqual(bounds.max.y, bowl.bounds.min.y, 0.001f);
                    Assert.Greater(gem.bounds.min.y, bowl.bounds.max.y);
                    Assert.Less(Vector3.Distance(glow.transform.position, gem.bounds.center), 0.001f);
                }
            }
        }

        [TestCase(89012)]
        [TestCase(2)]
        public void Generator_BossArenaPlacesBothHornsOnTheFloor(int seed)
        {
            var config = TestData.LoadConfig();
            generatorGo = new GameObject("TestBossHornGenerator");
            var gen = generatorGo.AddComponent<DungeonGenerator>();
            gen.randomSeed = false;

            Assert.IsTrue(gen.GenerateDungeon(config.dungeonTheme, seed));

            var room = gen.Layout.Rooms.Single(data => data.levelIndex == 6);
            var arena = gen.RoomRoots.Single(data => data.levelIndex == 6)
                .transform.Find("InfernoBossArena");
            var horns = arena.Cast<Transform>()
                .Where(child => child.name.StartsWith("Bone_006"))
                .ToArray();
            Assert.AreEqual(2, horns.Length, $"seed {seed} places both opposing horns");

            var center = gen.Layout.GridToWorldCenter(room.Center.x, room.Center.y);
            var reference = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Game/Prefabs/Levels/Level_6.prefab");
            foreach (var horn in horns)
            {
                var original = reference.transform.Find(horn.position.x < center.x ? "Bone_006 (1)" : "Bone_006");
                Assert.Less(Vector3.Distance(horn.position - center, original.localPosition), 0.001f);
                Assert.Less(Quaternion.Angle(horn.rotation, original.localRotation), 0.01f);
                Assert.AreEqual(original.localScale, horn.localScale);
                Assert.IsTrue(horn.GetComponent<MeshCollider>().enabled);
                var well = arena.Find("WellSmall_001(Clone)").GetComponent<BoxCollider>();
                Assert.Greater(Mathf.Abs(horn.position.x - center.x) - well.bounds.extents.x
                    - horn.GetComponent<MeshCollider>().bounds.extents.x, 2f);
            }

            var lava = arena.GetComponentInChildren<BossLava>();
            Assert.IsNotNull(lava);
            Assert.AreEqual(5, lava.GetComponents<BoxCollider>().Length, "one side is split around the gate");
            foreach (var channel in lava.GetComponents<BoxCollider>())
                Assert.IsTrue(channel.isTrigger);
            foreach (var dir in new[] { Vector3.forward, Vector3.back, Vector3.left, Vector3.right })
            {
                var mid = center + dir * 13.3f;
                var along = Vector3.Cross(dir, Vector3.up) * 4f;
                var sample = lava.IsHot(mid + along) ? mid + along : mid - along;
                Assert.IsTrue(lava.IsHot(sample));
                Assert.IsFalse(lava.IsHot(sample + Vector3.up * 0.5f));
            }
            var stones = arena.Cast<Transform>().Where(t => t.name == "BasaltCrossing").ToArray();
            Assert.GreaterOrEqual(stones.Length, 11);
            foreach (var stone in stones)
            {
                Assert.IsFalse(lava.IsHot(stone.position));
                Assert.Less(stone.GetComponent<BoxCollider>().size.y, 0.3f);
            }
            var door = room.doorways.Single();
            var entry = gen.Layout.GridToWorldCenter(door.cell.x, door.cell.y);
            var inward = new Vector3(-door.outwardDirection.x, 0f, -door.outwardDirection.y);
            for (float distance = 2f; distance < 10f; distance += 0.25f)
                Assert.IsFalse(lava.IsHot(entry + inward * distance));
            foreach (var spawn in room.enemySpawnCells)
                Assert.IsFalse(lava.IsHot(gen.Layout.GridToWorldCenter(spawn.x, spawn.y)));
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

