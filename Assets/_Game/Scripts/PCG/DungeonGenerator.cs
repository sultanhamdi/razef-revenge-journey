using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Levels;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

namespace Razef.PCG
{
    /// <summary>
    /// Builds the 3D modular dungeon in the scene from a <see cref="BSPDungeonLayout"/>,
    /// creates 7 connected <see cref="LevelRoot"/> rooms (Safe Room → Levels 1–5 → Boss Arena),
    /// places procedural obstacles & CoverPoints, and bakes a unified runtime NavMesh.
    /// </summary>
    public class DungeonGenerator : MonoBehaviour
    {
        [Header("BSP & Grid Settings")]
        public BSPDungeonSettings settings = new BSPDungeonSettings();

        [Header("Generation Seed")]
        public int seed = 12345;
        public bool randomSeed = true;

        [Header("Theme")]
        public DungeonTheme theme;

        public BSPDungeonLayout Layout { get; private set; }
        public List<LevelRoot> RoomRoots { get; } = new List<LevelRoot>();
        public NavMeshSurface UnifiedNavSurface { get; private set; }

        Transform levelRoot;

        public bool GenerateDungeon(DungeonTheme overrideTheme = null, int? seedOverride = null)
        {
            if (overrideTheme != null) theme = overrideTheme;
            ClearDungeon();

            if (seedOverride.HasValue)
                seed = seedOverride.Value;
            else if (randomSeed)
                seed = System.Environment.TickCount ^ System.Guid.NewGuid().GetHashCode();

            Layout = new BSPDungeonLayout(settings);
            if (!Layout.Generate(seed))
            {
                Debug.LogError($"[DungeonGenerator] Failed to generate valid BSP dungeon with seed {seed}.");
                return false;
            }

            BuildHierarchy();
            BuildFloorsAndWalls();
            BuildRooms();
            BuildDungeonDressing();
            BuildTraps();
            BuildDeadEndDecor();

            if (UnifiedNavSurface != null)
                UnifiedNavSurface.BuildNavMesh();

            Debug.Log($"[DungeonGenerator] Generated 7-room BSP dungeon (seed: {seed}, dead-ends: {Layout.DeadEndTips.Count}).");
            return true;
        }

        public void ClearDungeon()
        {
            RoomRoots.Clear();
            if (UnifiedNavSurface != null)
            {
                UnifiedNavSurface.RemoveData();
                UnifiedNavSurface = null;
            }
            if (levelRoot != null)
            {
                if (Application.isPlaying) Destroy(levelRoot.gameObject);
                else DestroyImmediate(levelRoot.gameObject);
                levelRoot = null;
            }
        }

        void BuildHierarchy()
        {
            var rootObj = new GameObject("GeneratedDungeon");
            rootObj.transform.SetParent(transform, false);
            levelRoot = rootObj.transform;

            UnifiedNavSurface = rootObj.AddComponent<NavMeshSurface>();
            UnifiedNavSurface.collectObjects = CollectObjects.Children;
            UnifiedNavSurface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        }

        void BuildFloorsAndWalls()
        {
            var geometry = new GameObject("Geometry").transform;
            geometry.SetParent(levelRoot, false);

            var rng = new System.Random(seed);
            float ts = settings.tileSize;
            int w = settings.mapWidth;
            int h = settings.mapHeight;

            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++)
                {
                    if (Layout.Grid[x, y] == TileType.Wall)
                        continue;

                    // Floor visual tile (DungeonModularPack Tile_A/Tile_B pivot is at top-left: x..x+4, z-4..z).
                    if (theme != null && theme.floorTiles != null && theme.floorTiles.Length > 0)
                    {
                        var tilePrefab = theme.floorTiles[rng.Next(theme.floorTiles.Length)];
                        if (tilePrefab != null)
                        {
                            var tile = Instantiate(tilePrefab, new Vector3(x * ts, 0f, (y + 1) * ts), Quaternion.identity, geometry);
                            tile.name = $"Tile_{x}_{y}";
                            StripNonStaticColliders(tile);
                        }
                    }

                    // Invisible floor collider for reliable CharacterController & NavMesh baking.
                    var floorCol = new GameObject($"FloorCol_{x}_{y}");
                    floorCol.transform.SetParent(geometry, false);
                    floorCol.transform.position = new Vector3((x + 0.5f) * ts, -0.5f, (y + 0.5f) * ts);
                    floorCol.isStatic = true;
                    var box = floorCol.AddComponent<BoxCollider>();
                    box.size = new Vector3(ts, 1f, ts);

                    // Build wall segments along any edge bordering a Wall cell.
                    BuildWallEdgesForCell(geometry, x, y, ts, rng);
                }
            }
        }

        void BuildWallEdgesForCell(Transform parent, int x, int y, float ts, System.Random rng)
        {
            // North (+Y grid -> +Z world)
            if (IsWall(x, y + 1))
                PlaceWallEdge(parent, $"Wall_N_{x}_{y}", new Vector3(x * ts, 0f, (y + 1) * ts), Quaternion.identity,
                    new Vector3((x + 0.5f) * ts, 2f, (y + 1) * ts + 0.2f), new Vector3(ts, 4f, 0.4f), rng.NextDouble() < 0.28);

            // South (-Y grid -> -Z world)
            if (IsWall(x, y - 1))
                PlaceWallEdge(parent, $"Wall_S_{x}_{y}", new Vector3(x * ts, 0f, y * ts), Quaternion.identity,
                    new Vector3((x + 0.5f) * ts, 2f, y * ts - 0.2f), new Vector3(ts, 4f, 0.4f), false);

            // East (+X grid -> +X world)
            if (IsWall(x + 1, y))
                PlaceWallEdge(parent, $"Wall_E_{x}_{y}", new Vector3((x + 1) * ts, 0f, y * ts), Quaternion.Euler(0f, -90f, 0f),
                    new Vector3((x + 1) * ts + 0.2f, 2f, (y + 0.5f) * ts), new Vector3(0.4f, 4f, ts), rng.NextDouble() < 0.22);

            // West (-X grid -> -X world)
            if (IsWall(x - 1, y))
                PlaceWallEdge(parent, $"Wall_W_{x}_{y}", new Vector3(x * ts, 0f, y * ts), Quaternion.Euler(0f, -90f, 0f),
                    new Vector3(x * ts - 0.2f, 2f, (y + 0.5f) * ts), new Vector3(0.4f, 4f, ts), rng.NextDouble() < 0.22);
        }

        void PlaceWallEdge(Transform parent, string name, Vector3 visualPos, Quaternion visualRot, Vector3 colCenter, Vector3 colSize, bool placeTorch)
        {
            if (theme != null && theme.wallPrefab != null)
            {
                var wall = Instantiate(theme.wallPrefab, visualPos, visualRot, parent);
                wall.name = name;
                StripNonStaticColliders(wall);

                if (placeTorch && theme.torchPrefab != null)
                {
                    var torch = Instantiate(theme.torchPrefab, wall.transform, false);
                    torch.transform.localPosition = new Vector3(settings.tileSize * 0.5f, 2.2f, 0.25f);
                    StripNonStaticColliders(torch);

                    var lightObj = new GameObject("TorchLight");
                    lightObj.transform.SetParent(torch.transform, false);
                    lightObj.transform.localPosition = new Vector3(0f, 0.4f, 0.35f);
                    var light = lightObj.AddComponent<Light>();
                    light.type = LightType.Point;
                    light.color = new Color(1f, 0.68f, 0.38f);
                    light.intensity = 1.4f;
                    light.range = 9f;
                    light.shadows = LightShadows.None;
                }
            }

            var colObj = new GameObject($"{name}_Col");
            colObj.transform.SetParent(parent, false);
            colObj.transform.position = colCenter;
            colObj.layer = Layers.Obstacle;
            colObj.isStatic = true;
            var box = colObj.AddComponent<BoxCollider>();
            box.size = colSize;
            var mod = colObj.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable
        }

        bool IsWall(int x, int y) => !Layout.IsInsideGrid(x, y) || Layout.Grid[x, y] == TileType.Wall;

        void BuildRooms()
        {
            float ts = settings.tileSize;

            foreach (var roomData in Layout.Rooms)
            {
                var roomGo = new GameObject($"Room_{roomData.levelIndex}");
                roomGo.transform.SetParent(levelRoot, false);
                var root = roomGo.AddComponent<LevelRoot>();
                root.levelIndex = roomData.levelIndex;
                root.navSurface = UnifiedNavSurface;
                root.cameraZoom = roomData.levelIndex == 6 ? 1.25f : 1f;

                // Interior bounds shrunk by 0.6m so the player is cleanly inside the room before doors lock.
                Vector3 min = new Vector3(roomData.x * ts + 0.6f, -1f, roomData.y * ts + 0.6f);
                Vector3 max = new Vector3((roomData.x + roomData.width) * ts - 0.6f, 4f, (roomData.y + roomData.height) * ts - 0.6f);
                root.roomBounds = new Bounds((min + max) * 0.5f, max - min);

                // Player spawn
                var pSpawn = new GameObject("PlayerSpawn").transform;
                pSpawn.SetParent(roomGo.transform, false);
                pSpawn.position = Layout.GridToWorldCenter(roomData.playerSpawnCell.x, roomData.playerSpawnCell.y);
                root.playerSpawn = pSpawn;

                // Altar
                var altarPoint = new GameObject("AltarPoint").transform;
                altarPoint.SetParent(roomGo.transform, false);
                altarPoint.position = Layout.GridToWorldCenter(roomData.altarCell.x, roomData.altarCell.y);
                root.altarPoint = altarPoint;
                root.altar = SpawnAltar(altarPoint);

                // Doors (entrance & exit) start open so the player can explore corridors and enter the room before they lock.
                var doorList = new List<Door>();
                foreach (var dw in roomData.doorways)
                {
                    var door = BuildDoor(roomGo.transform, dw, startOpen: true);
                    doorList.Add(door);
                    if (dw.isEntrance) root.entranceDoor = door;
                    else root.exitDoor = door;
                }
                if (root.exitDoor == null && doorList.Count > 0)
                    root.exitDoor = doorList[0];
                root.doors = doorList.ToArray();

                // Enemy spawns
                var spawnsParent = new GameObject("EnemySpawns").transform;
                spawnsParent.SetParent(roomGo.transform, false);
                var spawnTransforms = new List<Transform>();
                for (int i = 0; i < roomData.enemySpawnCells.Count; i++)
                {
                    var cell = roomData.enemySpawnCells[i];
                    var t = new GameObject($"Spawn_{i}").transform;
                    t.SetParent(spawnsParent, false);
                    t.position = Layout.GridToWorldCenter(cell.x, cell.y);
                    spawnTransforms.Add(t);
                }
                root.enemySpawns = spawnTransforms.ToArray();

                // Patrol points
                var patrolParent = new GameObject("PatrolPoints").transform;
                patrolParent.SetParent(roomGo.transform, false);
                var patrolTransforms = new List<Transform>();
                for (int i = 0; i < roomData.patrolCells.Count; i++)
                {
                    var cell = roomData.patrolCells[i];
                    var t = new GameObject($"Patrol_{i}").transform;
                    t.SetParent(patrolParent, false);
                    t.position = Layout.GridToWorldCenter(cell.x, cell.y);
                    patrolTransforms.Add(t);
                }
                root.patrolPoints = patrolTransforms.ToArray();

                // Obstacles & CoverPoints
                BuildObstaclesAndCovers(roomGo.transform, roomData);
                root.RefreshCoverPoints();

                RoomRoots.Add(root);
            }
        }

        Altar SpawnAltar(Transform parent)
        {
            if (theme != null && theme.altarPrefab != null)
            {
                var go = Instantiate(theme.altarPrefab, parent, false);
                go.name = "Altar";
                return go.GetComponent<Altar>();
            }

            var fallback = new GameObject("Altar");
            fallback.transform.SetParent(parent, false);
            var altar = fallback.AddComponent<Altar>();
            altar.visual = new GameObject("Visual");
            altar.visual.transform.SetParent(fallback.transform, false);
            return altar;
        }

        Door BuildDoor(Transform parent, DoorwayCell dw, bool startOpen)
        {
            float ts = settings.tileSize;
            Vector3 center = Layout.GridToWorldCenter(dw.cell.x, dw.cell.y);
            Vector3 fwd = new Vector3(dw.outwardDirection.x, 0f, dw.outwardDirection.y);
            if (fwd.sqrMagnitude < 0.01f) fwd = Vector3.forward;
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);

            var doorObj = new GameObject(dw.isEntrance ? "EntranceDoor" : "ExitDoor");
            doorObj.transform.SetParent(parent, false);
            doorObj.transform.SetPositionAndRotation(center, rot);

            var door = doorObj.AddComponent<Door>();
            door.startOpen = startOpen;
            door.openOffset = new Vector3(0f, -4.1f, 0f);
            door.passZone = new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(ts * 0.85f, 2f, 1.5f));

            // Panel collider carrier (no primitive MeshRenderer so FinalArtTests stays clean).
            var panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(doorObj.transform, false);
            panelObj.transform.localPosition = new Vector3(0f, 2f, 0f);
            panelObj.layer = Layers.Obstacle;

            var col = panelObj.AddComponent<BoxCollider>();
            col.size = new Vector3(ts, 4f, 0.5f);

            var navObs = panelObj.AddComponent<NavMeshObstacle>();
            navObs.shape = NavMeshObstacleShape.Box;
            navObs.size = new Vector3(ts, 4f, 0.5f);
            navObs.carving = true;
            navObs.enabled = !startOpen;

            if (theme != null && theme.doorSlabPrefab != null)
            {
                var slab = Instantiate(theme.doorSlabPrefab, panelObj.transform, false);
                slab.name = "Slab";
                slab.transform.localPosition = new Vector3(-ts * 0.5f, -2f, 0f);
                slab.transform.localScale = new Vector3(ts / 4f, 1f, 1.5f);
                StripNonStaticColliders(slab);
            }

            if (theme != null && theme.archPrefab != null)
            {
                var arch = Instantiate(theme.archPrefab, doorObj.transform, false);
                arch.name = "Arch";
                arch.transform.localPosition = new Vector3(-ts * 0.5f, 0f, 0f);
                StripNonStaticColliders(arch);
            }

            door.panel = panelObj.transform;
            return door;
        }

        void BuildObstaclesAndCovers(Transform parent, DungeonRoom roomData)
        {
            var obsRoot = new GameObject("Obstacles").transform;
            obsRoot.SetParent(parent, false);

            for (int i = 0; i < roomData.obstacles.Count; i++)
            {
                var obs = roomData.obstacles[i];
                Vector3 pos = Layout.GridToWorldCenter(obs.cell.x, obs.cell.y);

                var colObj = new GameObject($"Obstacle_{i}_{obs.kind}");
                colObj.transform.SetParent(obsRoot, false);
                colObj.transform.position = new Vector3(pos.x, 1f, pos.z);
                colObj.layer = Layers.Obstacle;
                colObj.isStatic = true;

                var box = colObj.AddComponent<BoxCollider>();
                box.size = new Vector3(obs.size.x, 2f, obs.size.y);

                var mod = colObj.AddComponent<NavMeshModifier>();
                mod.overrideArea = true;
                mod.area = 1; // Not Walkable

                var visualPrefab = GetObstaclePrefab(obs.kind);
                if (visualPrefab != null)
                {
                    var vis = Instantiate(visualPrefab, new Vector3(pos.x, 0f, pos.z), Quaternion.identity, colObj.transform);
                    vis.name = "Visual";
                    if (obs.kind == ObstacleKind.PartitionWall)
                    {
                        vis.transform.localPosition = new Vector3(-1.4f, -1f, 0f);
                        vis.transform.localScale = new Vector3(0.7f, 0.65f, 1f);
                    }
                    StripNonStaticColliders(vis);
                }
            }

            var coverRoot = new GameObject("CoverPoints").transform;
            coverRoot.SetParent(parent, false);
            for (int i = 0; i < roomData.coverPositions.Count; i++)
            {
                Vector2 p = roomData.coverPositions[i];
                var coverObj = new GameObject($"Cover_{i}");
                coverObj.transform.SetParent(coverRoot, false);
                coverObj.transform.position = new Vector3(p.x, 0f, p.y);
                coverObj.AddComponent<CoverPoint>();
            }
            // Corner pillars & perimeter dressing so rooms aren't bare.
            BuildRoomCornerPillars(parent, roomData);
        }

        void BuildRoomCornerPillars(Transform parent, DungeonRoom roomData)
        {
            if (theme == null || theme.cornerPillarPrefab == null) return;
            float ts = settings.tileSize;
            var corners = new[]
            {
                new Vector3(roomData.x * ts + 0.35f, 0f, roomData.y * ts + 0.35f),
                new Vector3((roomData.x + roomData.width) * ts - 0.35f, 0f, roomData.y * ts + 0.35f),
                new Vector3(roomData.x * ts + 0.35f, 0f, (roomData.y + roomData.height) * ts - 0.35f),
                new Vector3((roomData.x + roomData.width) * ts - 0.35f, 0f, (roomData.y + roomData.height) * ts - 0.35f),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                var p = Instantiate(theme.cornerPillarPrefab, corners[i], Quaternion.identity, parent);
                p.name = $"CornerPillar_{i}";
                p.transform.localScale = new Vector3(1.5f, 1.1f, 1.5f);
                StripNonStaticColliders(p);
            }
        }

        void BuildDeadEndDecor()
        {
            var decorRoot = new GameObject("DeadEndTraps").transform;
            decorRoot.SetParent(levelRoot, false);

            for (int i = 0; i < Layout.DeadEndTips.Count; i++)
            {
                var cell = Layout.DeadEndTips[i];
                Vector3 pos = Layout.GridToWorldCenter(cell.x, cell.y);

                var trapObj = new GameObject($"DeadEndTrap_{i}");
                trapObj.transform.SetParent(decorRoot, false);
                trapObj.transform.position = pos;

                if (theme != null && theme.deadEndDecorPrefab != null)
                {
                    var prop = Instantiate(theme.deadEndDecorPrefab, pos + new Vector3(0.9f, 0f, 0.9f), Quaternion.identity, trapObj.transform);
                    prop.name = "WarningCandle";
                    StripNonStaticColliders(prop);
                }
            }
        }

        void BuildTraps()
        {
            var trapRoot = new GameObject("GeneratedTraps").transform;
            trapRoot.SetParent(levelRoot, false);

            for (int i = 0; i < Layout.TrapPlacements.Count; i++)
            {
                var placement = Layout.TrapPlacements[i];
                Vector3 position = Layout.GridToWorldCenter(placement.cell.x, placement.cell.y);
                var trapObject = new GameObject($"Trap_{i}_{placement.kind}");
                trapObject.transform.SetParent(trapRoot, false);
                var forward = new Vector3(placement.forward.x, 0f, placement.forward.y);
                trapObject.transform.SetPositionAndRotation(position, Quaternion.LookRotation(forward, Vector3.up));
                var trap = trapObject.AddComponent<DungeonTrap>();
                trap.Configure(placement.kind, GetTrapVisual(placement.kind));
            }
        }

        GameObject GetTrapVisual(DungeonTrapKind kind)
        {
            if (theme == null) return null;
            return kind switch
            {
                DungeonTrapKind.Spikes => theme.spikeTrapPrefab,
                DungeonTrapKind.Swing => theme.swingTrapPrefab,
                DungeonTrapKind.Spear => theme.spearTrapPrefab,
                DungeonTrapKind.Blade => theme.bladeTrapPrefab,
                DungeonTrapKind.TrapDoor => theme.floorTrapDoorPrefab,
                _ => null
            };
        }

        void BuildDungeonDressing()
        {
            if (theme == null) return;
            var wallDecor = theme.corridorWallDecorPrefabs;
            var floorDecor = theme.corridorFloorDecorPrefabs;
            var roomEdgeDecor = theme.roomEdgeDecorPrefabs;
            if ((wallDecor == null || wallDecor.Length == 0) && (floorDecor == null || floorDecor.Length == 0)
                && (roomEdgeDecor == null || roomEdgeDecor.Length == 0))
                return;

            var dressingRoot = new GameObject("DungeonDressing").transform;
            dressingRoot.SetParent(levelRoot, false);
            var rng = new System.Random(unchecked(seed ^ 0x2C9277B5));
            var wallDecorCells = new List<Vector2Int>();
            var floorDecorCells = new List<Vector2Int>();

            for (int x = 0; x < settings.mapWidth; x++)
            {
                for (int y = 0; y < settings.mapHeight; y++)
                {
                    if (Layout.Grid[x, y] != TileType.Corridor) continue;
                    var cell = new Vector2Int(x, y);

                    if (wallDecor != null && wallDecor.Length > 0 &&
                        rng.NextDouble() < 0.68 && HasDecorClearance(cell, wallDecorCells, 1))
                    {
                        PlaceCorridorWallDecor(dressingRoot, cell, wallDecor, rng);
                        wallDecorCells.Add(cell);
                    }

                    if (floorDecor != null && floorDecor.Length > 0 &&
                        rng.NextDouble() < 0.22 && HasDecorClearance(cell, floorDecorCells, 1) &&
                        !NearTrap(cell, 1))
                    {
                        PlaceCorridorFloorDecor(dressingRoot, cell, floorDecor, rng);
                        floorDecorCells.Add(cell);
                    }
                }
            }

            if (wallDecor != null && wallDecor.Length > 0)
                PlaceRoomWallDecor(dressingRoot, wallDecor, rng);
            if (roomEdgeDecor != null && roomEdgeDecor.Length > 0)
                PlaceRoomEdgeDecor(dressingRoot, roomEdgeDecor, rng);
        }

        void PlaceCorridorWallDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            var walls = new List<(Vector3 position, Quaternion rotation)>();
            float ts = settings.tileSize;
            Vector3 center = Layout.GridToWorldCenter(cell.x, cell.y);
            if (IsWall(cell.x, cell.y + 1))
                walls.Add((new Vector3(center.x, 2f, (cell.y + 1) * ts + 0.08f), Quaternion.LookRotation(Vector3.back)));
            if (IsWall(cell.x, cell.y - 1))
                walls.Add((new Vector3(center.x, 2f, cell.y * ts - 0.08f), Quaternion.LookRotation(Vector3.forward)));
            if (IsWall(cell.x + 1, cell.y))
                walls.Add((new Vector3((cell.x + 1) * ts + 0.08f, 2f, center.z), Quaternion.LookRotation(Vector3.left)));
            if (IsWall(cell.x - 1, cell.y))
                walls.Add((new Vector3(cell.x * ts - 0.08f, 2f, center.z), Quaternion.LookRotation(Vector3.right)));
            if (walls.Count == 0) return;

            var wall = walls[rng.Next(walls.Count)];
            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent, wall.position, wall.rotation, 0.8f + (float)rng.NextDouble() * 0.2f);
        }

        void PlaceCorridorFloorDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            float ts = settings.tileSize;
            Vector3 center = Layout.GridToWorldCenter(cell.x, cell.y);
            var sides = new List<Vector2Int>();
            if (IsWall(cell.x, cell.y + 1)) sides.Add(Vector2Int.up);
            if (IsWall(cell.x, cell.y - 1)) sides.Add(Vector2Int.down);
            if (IsWall(cell.x + 1, cell.y)) sides.Add(Vector2Int.right);
            if (IsWall(cell.x - 1, cell.y)) sides.Add(Vector2Int.left);
            if (sides.Count == 0) return;

            Vector2Int side = sides[rng.Next(sides.Count)];
            Vector3 offset = new Vector3(side.x, 0f, side.y) * (ts * 0.32f);
            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent, center + offset, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), 0.8f + (float)rng.NextDouble() * 0.2f);
        }

        void PlaceRoomWallDecor(Transform parent, GameObject[] prefabs, System.Random rng)
        {
            float ts = settings.tileSize;
            foreach (var room in Layout.Rooms)
            {
                for (int x = room.x + 1; x < room.x + room.width - 1; x += 2)
                {
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(x, room.y);
                        if (IsWall(x, room.y - 1) && !NearDoorway(room, cell))
                            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent,
                                new Vector3((x + 0.5f) * ts, 2f, room.y * ts - 0.08f),
                                Quaternion.LookRotation(Vector3.forward), 0.9f);
                    }
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(x, room.y + room.height - 1);
                        if (IsWall(x, room.y + room.height) && !NearDoorway(room, cell))
                            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent,
                                new Vector3((x + 0.5f) * ts, 2f, (room.y + room.height) * ts + 0.08f),
                                Quaternion.LookRotation(Vector3.back), 0.9f);
                    }
                }

                for (int y = room.y + 1; y < room.y + room.height - 1; y += 2)
                {
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(room.x, y);
                        if (IsWall(room.x - 1, y) && !NearDoorway(room, cell))
                            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent,
                                new Vector3(room.x * ts - 0.08f, 2f, (y + 0.5f) * ts),
                                Quaternion.LookRotation(Vector3.right), 0.9f);
                    }
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(room.x + room.width - 1, y);
                        if (IsWall(room.x + room.width, y) && !NearDoorway(room, cell))
                            SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent,
                                new Vector3((room.x + room.width) * ts + 0.08f, 2f, (y + 0.5f) * ts),
                                Quaternion.LookRotation(Vector3.left), 0.9f);
                    }
                }
            }
        }

        void PlaceRoomEdgeDecor(Transform parent, GameObject[] prefabs, System.Random rng)
        {
            foreach (var room in Layout.Rooms)
            {
                var candidates = new List<(Vector2Int cell, Vector3 inward)>();
                for (int x = room.x + 1; x < room.x + room.width - 1; x++)
                {
                    candidates.Add((new Vector2Int(x, room.y), Vector3.forward));
                    candidates.Add((new Vector2Int(x, room.y + room.height - 1), Vector3.back));
                }
                for (int y = room.y + 1; y < room.y + room.height - 1; y++)
                {
                    candidates.Add((new Vector2Int(room.x, y), Vector3.right));
                    candidates.Add((new Vector2Int(room.x + room.width - 1, y), Vector3.left));
                }

                var occupied = new List<Vector2Int>();
                int placed = 0;
                int target = room.levelIndex == 6 ? 6 : 5;
                foreach (var candidate in candidates.OrderBy(_ => rng.Next()))
                {
                    var cell = candidate.cell;
                    if (Layout.Grid[cell.x, cell.y] != TileType.Floor
                        || NearDoorway(room, cell)
                        || room.obstacles.Any(obstacle => obstacle.cell == cell)
                        || room.enemySpawnCells.Any(spawn => Mathf.Abs(spawn.x - cell.x) <= 1 && Mathf.Abs(spawn.y - cell.y) <= 1)
                        || (Mathf.Abs(room.playerSpawnCell.x - cell.x) <= 1 && Mathf.Abs(room.playerSpawnCell.y - cell.y) <= 1)
                        || NearTrap(cell, 1)
                        || !HasDecorClearance(cell, occupied, 1))
                        continue;

                    Vector3 position = Layout.GridToWorldCenter(cell.x, cell.y);
                    var prefab = prefabs[rng.Next(prefabs.Length)];
                    float scale = 0.85f + (float)rng.NextDouble() * 0.2f;
                    SpawnDecoration(prefab, parent, position, Quaternion.LookRotation(candidate.inward), scale);
                    occupied.Add(cell);
                    placed++;
                    if (placed >= target) break;
                }
            }
        }

        bool NearDoorway(DungeonRoom room, Vector2Int cell)
        {
            foreach (var doorway in room.doorways)
                if (Mathf.Abs(doorway.cell.x - cell.x) <= 1 && Mathf.Abs(doorway.cell.y - cell.y) <= 1)
                    return true;
            return false;
        }

        bool NearTrap(Vector2Int cell, int margin)
        {
            foreach (var trap in Layout.TrapPlacements)
                if (Mathf.Abs(trap.cell.x - cell.x) <= margin && Mathf.Abs(trap.cell.y - cell.y) <= margin)
                    return true;
            return false;
        }

        static bool HasDecorClearance(Vector2Int cell, List<Vector2Int> occupied, int margin)
        {
            foreach (var other in occupied)
                if (Mathf.Abs(cell.x - other.x) <= margin && Mathf.Abs(cell.y - other.y) <= margin)
                    return false;
            return true;
        }

        static void SpawnDecoration(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, float scale)
        {
            if (prefab == null) return;
            var decoration = Instantiate(prefab, position, rotation, parent);
            StripNonStaticColliders(decoration);
            decoration.transform.localScale = Vector3.one * scale;
        }

        GameObject GetObstaclePrefab(ObstacleKind kind)
        {
            if (theme == null) return null;
            return kind switch
            {
                ObstacleKind.StonePillar => theme.stonePillarPrefab,
                ObstacleKind.PartitionWall => theme.partitionWallPrefab,
                ObstacleKind.AlchemyTable => theme.alchemyTablePrefab,
                ObstacleKind.Bookshelf => theme.bookshelfPrefab,
                ObstacleKind.BarrelCluster => theme.barrelClusterPrefab,
                _ => theme.stonePillarPrefab
            };
        }

        static void StripNonStaticColliders(GameObject go)
        {
            foreach (var c in go.GetComponentsInChildren<Collider>(true))
                c.enabled = false;
        }

        void OnDrawGizmos()
        {
            if (Layout == null || Layout.Rooms == null) return;
            float ts = settings.tileSize;
            foreach (var room in Layout.Rooms)
            {
                Gizmos.color = room.levelIndex == 0 ? Color.green : (room.levelIndex == 6 ? Color.red : Color.yellow);
                Vector3 center = new Vector3((room.x + room.width * 0.5f) * ts, 0.25f, (room.y + room.height * 0.5f) * ts);
                Vector3 size = new Vector3(room.width * ts, 0.25f, room.height * ts);
                Gizmos.DrawWireCube(center, size);
            }
        }
    }
}
