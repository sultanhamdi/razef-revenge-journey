using System.Collections.Generic;
using System.Linq;
using Razef.Combat;
using Razef.Core;
using Razef.Levels;
using Razef.Player;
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
        const int WallTierCount = 3;
        const float WallTierHeight = 4f;
        const float ObstacleHeight = PlayerController.JumpHeight + PlayerController.AirJumpHeight + 0.3f;
        const float PillarSpacing = 0.95f;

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
        readonly HashSet<Vector2Int> wallPillarCells = new HashSet<Vector2Int>();
        readonly List<Bounds> placedDecorationBounds = new List<Bounds>();
        readonly List<Bounds> floorDecorationBounds = new List<Bounds>();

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
            BuildWallTorches();
            BuildTraps();
            BuildInfernalBossArena();
            BuildDungeonDressing();
            BuildDeadEndDecor();

            if (UnifiedNavSurface != null)
                UnifiedNavSurface.BuildNavMesh();

            Debug.Log($"[DungeonGenerator] Generated 7-room BSP dungeon (seed: {seed}, dead-ends: {Layout.DeadEndTips.Count}).");
            return true;
        }

        public void ClearDungeon()
        {
            RoomRoots.Clear();
            wallPillarCells.Clear();
            placedDecorationBounds.Clear();
            floorDecorationBounds.Clear();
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
                    BuildWallEdgesForCell(geometry, x, y, ts);
                }
            }

            BuildCeiling(geometry, rng);
        }

        void BuildCeiling(Transform parent, System.Random rng)
        {
            if (theme == null || theme.wallPrefab == null) return;

            float ts = settings.tileSize;
            float ceilingHeight = WallTierCount * WallTierHeight;
            int minX = settings.mapWidth;
            int minY = settings.mapHeight;
            int maxX = -1;
            int maxY = -1;
            for (int x = 0; x < settings.mapWidth; x++)
            {
                for (int y = 0; y < settings.mapHeight; y++)
                {
                    if (Layout.Grid[x, y] == TileType.Wall) continue;
                    minX = Mathf.Min(minX, x);
                    minY = Mathf.Min(minY, y);
                    maxX = Mathf.Max(maxX, x);
                    maxY = Mathf.Max(maxY, y);
                }
            }

            for (int x = 0; x < settings.mapWidth; x++)
            {
                for (int y = 0; y < settings.mapHeight; y++)
                {
                    if (Layout.Grid[x, y] == TileType.Wall) continue;

                    var tilePrefab = theme.floorTiles != null && theme.floorTiles.Length > 0
                        ? theme.floorTiles[rng.Next(theme.floorTiles.Length)]
                        : null;
                    if (tilePrefab != null)
                    {
                        var ceiling = Instantiate(tilePrefab,
                            new Vector3(x * ts, ceilingHeight - 0.11f, y * ts),
                            Quaternion.Euler(180f, 0f, 0f), parent);
                        ceiling.name = $"Ceiling_{x}_{y}";
                        ceiling.transform.localScale = new Vector3(1.005f, 1f, 1.005f);
                        StripNonStaticColliders(ceiling);
                    }

                    var roofSlab = Instantiate(theme.wallPrefab,
                        new Vector3(x * ts, ceilingHeight, y * ts),
                        Quaternion.Euler(90f, 0f, 0f), parent);
                    roofSlab.name = $"RoofSlab_{x}_{y}";
                    roofSlab.transform.localScale = new Vector3(1.005f, 1f, 1.005f);
                    StripNonStaticColliders(roofSlab);
                }
            }

            var roofColliderObject = new GameObject("RoofCollider");
            roofColliderObject.transform.SetParent(parent, false);
            roofColliderObject.transform.position = new Vector3(
                (minX + maxX + 1) * ts * 0.5f, ceilingHeight, (minY + maxY + 1) * ts * 0.5f);
            roofColliderObject.layer = Layers.Obstacle;
            roofColliderObject.isStatic = true;
            var roofCollider = roofColliderObject.AddComponent<BoxCollider>();
            roofCollider.size = new Vector3((maxX - minX + 1) * ts, 0.22f, (maxY - minY + 1) * ts);
            var navModifier = roofColliderObject.AddComponent<NavMeshModifier>();
            navModifier.overrideArea = true;
            navModifier.area = 1;
        }

        void BuildWallEdgesForCell(Transform parent, int x, int y, float ts)
        {
            // North (+Y grid -> +Z world)
            if (IsWall(x, y + 1))
                PlaceWallEdge(parent, $"Wall_N_{x}_{y}", new Vector3(x * ts, 0f, (y + 1) * ts), Quaternion.identity,
                    new Vector3((x + 0.5f) * ts, 2f, (y + 1) * ts + 0.2f), new Vector3(ts, 4f, 0.4f));

            // South (-Y grid -> -Z world)
            if (IsWall(x, y - 1))
                PlaceWallEdge(parent, $"Wall_S_{x}_{y}", new Vector3(x * ts, 0f, y * ts), Quaternion.identity,
                    new Vector3((x + 0.5f) * ts, 2f, y * ts - 0.2f), new Vector3(ts, 4f, 0.4f));

            // East (+X grid -> +X world)
            if (IsWall(x + 1, y))
                PlaceWallEdge(parent, $"Wall_E_{x}_{y}", new Vector3((x + 1) * ts, 0f, y * ts), Quaternion.Euler(0f, -90f, 0f),
                    new Vector3((x + 1) * ts + 0.2f, 2f, (y + 0.5f) * ts), new Vector3(0.4f, 4f, ts));

            // West (-X grid -> -X world)
            if (IsWall(x - 1, y))
                PlaceWallEdge(parent, $"Wall_W_{x}_{y}", new Vector3(x * ts, 0f, y * ts), Quaternion.Euler(0f, -90f, 0f),
                    new Vector3(x * ts - 0.2f, 2f, (y + 0.5f) * ts), new Vector3(0.4f, 4f, ts));
        }

        void PlaceWallEdge(Transform parent, string name, Vector3 visualPos, Quaternion visualRot, Vector3 colCenter, Vector3 colSize)
        {
            if (theme != null && theme.wallPrefab != null)
            {
                for (int tier = 0; tier < WallTierCount; tier++)
                {
                    var tierPosition = visualPos + Vector3.up * (WallTierHeight * tier);
                    var wall = Instantiate(theme.wallPrefab, tierPosition, visualRot, parent);
                    wall.name = tier == 0 ? name : $"{name}_Tier_{tier + 1}";
                    StripNonStaticColliders(wall);
                }
            }

            var colObj = new GameObject($"{name}_Col");
            colObj.transform.SetParent(parent, false);
            colObj.transform.position = new Vector3(colCenter.x, WallTierCount * WallTierHeight * 0.5f, colCenter.z);
            colObj.layer = Layers.Obstacle;
            colObj.isStatic = true;
            var box = colObj.AddComponent<BoxCollider>();
            box.size = new Vector3(colSize.x, WallTierCount * WallTierHeight, colSize.z);
            var mod = colObj.AddComponent<NavMeshModifier>();
            mod.overrideArea = true;
            mod.area = 1; // Not Walkable

        }

        void BuildWallTorches()
        {
            if (theme == null || theme.torchPrefab == null) return;
            var torchRoot = new GameObject("WallTorches").transform;
            torchRoot.SetParent(levelRoot, false);
            foreach (var room in Layout.Rooms)
            {
                for (int side = 0; side < 4; side++)
                {
                    foreach (float along in WallTorchOffsets(room, side))
                    {
                        Vector3 inward = side switch
                        {
                            0 => Vector3.forward,
                            1 => Vector3.back,
                            2 => Vector3.right,
                            _ => Vector3.left
                        };
                        Vector3 position;
                        if (side < 2)
                        {
                            int y = side == 0 ? room.y : room.y + room.height - 1;
                            position = new Vector3(along, 0f, (y + 0.5f) * settings.tileSize);
                        }
                        else
                        {
                            int x = side == 2 ? room.x : room.x + room.width - 1;
                            position = new Vector3((x + 0.5f) * settings.tileSize, 0f, along);
                        }
                        if (side == 0) position.z = room.y * settings.tileSize;
                        else if (side == 1) position.z = (room.y + room.height) * settings.tileSize;
                        else if (side == 2) position.x = room.x * settings.tileSize;
                        else position.x = (room.x + room.width) * settings.tileSize;
                        PlaceWallTorch(torchRoot, position + Vector3.up * 4.2f, inward);
                    }

                }
            }
        }

        IEnumerable<float> WallTorchOffsets(DungeonRoom room, int side)
        {
            float tileSize = settings.tileSize;
            float length = (side < 2 ? room.width : room.height) * tileSize;
            float minimum = 1.2f;
            float maximum = length - minimum;
            if (maximum <= minimum) yield break;

            var exclusions = new List<(float center, float radius)>
            {
                (length * 0.5f, 1.7f)
            };
            foreach (var doorway in room.doorways)
            {
                bool onSide = side == 0 && doorway.cell.y == room.y - 1
                    || side == 1 && doorway.cell.y == room.y + room.height
                    || side == 2 && doorway.cell.x == room.x - 1
                    || side == 3 && doorway.cell.x == room.x + room.width;
                if (!onSide) continue;
                float coordinate = side < 2 ? (doorway.cell.x + 0.5f) * tileSize
                    : (doorway.cell.y + 0.5f) * tileSize;
                float start = side < 2 ? room.x * tileSize : room.y * tileSize;
                exclusions.Add((coordinate - start, tileSize * 0.65f));
            }

            var candidates = new List<float>();
            for (float offset = minimum; offset <= maximum; offset += 0.25f)
            {
                if (exclusions.Any(exclusion => Mathf.Abs(offset - exclusion.center) < exclusion.radius))
                    continue;
                candidates.Add(offset);
            }

            var selected = new List<float>();
            for (int lamp = 0; lamp < 2; lamp++)
            {
                float target = length * (lamp + 1f) / 3f;
                var available = candidates
                    .Where(offset => selected.All(existing => Mathf.Abs(offset - existing) >= 2.5f))
                    .OrderBy(offset => Mathf.Abs(offset - target))
                    .ToList();
                if (available.Count == 0) yield break;
                float candidate = available[0];
                selected.Add(candidate);
                candidates.Remove(candidate);
            }

            foreach (float offset in selected.OrderBy(value => value))
                yield return (side < 2 ? room.x : room.y) * tileSize + offset;
        }

        void PlaceWallTorch(Transform parent, Vector3 position, Vector3 inward)
        {
            var torch = Instantiate(theme.torchPrefab, position, Quaternion.LookRotation(inward), parent);
            AlignBackToWall(torch.transform, position, inward);
            ConfigurePhysicalDecoration(torch);
            var bounds = GetWorldRendererBounds(torch.transform);
            if (bounds.HasValue) placedDecorationBounds.Add(bounds.Value);

            var lightObj = new GameObject("TorchLight");
            lightObj.transform.SetParent(torch.transform, false);
            lightObj.transform.localPosition = new Vector3(0f, 0.4f, 0.35f);
            var light = lightObj.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.68f, 0.38f);
            light.intensity = 1.25f;
            light.range = 7f;
            light.shadows = LightShadows.None;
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

                // Every gate starts closed. GameManager opens only the active room's route and the next entrance.
                var doorList = new List<Door>();
                foreach (var dw in roomData.doorways)
                {
                    var door = BuildDoor(roomGo.transform, dw);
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
                var generatedAltar = go.GetComponent<Altar>();
                if (generatedAltar != null) generatedAltar.SetAvailable(false);
                return generatedAltar;
            }

            var fallback = new GameObject("Altar");
            fallback.transform.SetParent(parent, false);
            var altar = fallback.AddComponent<Altar>();
            altar.visual = new GameObject("Visual");
            altar.visual.transform.SetParent(fallback.transform, false);
            return altar;
        }

        Door BuildDoor(Transform parent, DoorwayCell dw)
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
            door.startOpen = false;
            float gateHeight = WallTierCount * WallTierHeight;
            door.openOffset = new Vector3(0f, -gateHeight - 0.1f, 0f);
            door.passZone = new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(ts * 0.85f, 2f, 1.5f));

            // Panel collider carrier (no primitive MeshRenderer so FinalArtTests stays clean).
            var panelObj = new GameObject("Panel");
            panelObj.transform.SetParent(doorObj.transform, false);
            panelObj.transform.localPosition = new Vector3(0f, gateHeight * 0.5f, 0f);
            panelObj.layer = Layers.Obstacle;

            var col = panelObj.AddComponent<BoxCollider>();
            col.size = new Vector3(ts, gateHeight, 0.5f);

            var navObs = panelObj.AddComponent<NavMeshObstacle>();
            navObs.shape = NavMeshObstacleShape.Box;
            navObs.size = new Vector3(ts, gateHeight, 0.5f);
            navObs.carving = true;
            navObs.enabled = true;

            if (theme != null && theme.doorSlabPrefab != null)
            {
                var slab = Instantiate(theme.doorSlabPrefab, panelObj.transform, false);
                slab.name = "Slab";
                slab.transform.localPosition = new Vector3(-ts * 0.5f, -gateHeight * 0.5f, 0f);
                slab.transform.localScale = new Vector3(ts / 4f, gateHeight / 4f, 1.5f);
                StripNonStaticColliders(slab);
            }

            if (theme != null && theme.archPrefab != null)
            {
                var arch = Instantiate(theme.archPrefab, doorObj.transform, false);
                arch.name = "Arch";
                arch.transform.localPosition = Vector3.zero;
                arch.transform.localScale = new Vector3(ts / 2.5f, gateHeight / 3.46f, 1f);
                StripNonStaticColliders(arch);
                AddArchColliders(arch);
            }

            door.ConfigurePanel(panelObj.transform, opened: false);
            return door;
        }

        static void AddArchColliders(GameObject arch)
        {
            SetLayerRecursively(arch.transform, Layers.Obstacle);
            foreach (var filter in arch.GetComponentsInChildren<MeshFilter>(true))
            {
                if (filter.sharedMesh == null) continue;
                var collider = filter.GetComponent<MeshCollider>();
                if (collider == null) collider = filter.gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = filter.sharedMesh;
                collider.convex = false;
                collider.isTrigger = false;
                collider.enabled = true;

                var modifier = filter.GetComponent<NavMeshModifier>();
                if (modifier == null) modifier = filter.gameObject.AddComponent<NavMeshModifier>();
                modifier.overrideArea = true;
                modifier.area = 1;
            }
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
                colObj.transform.position = pos;
                colObj.layer = Layers.Obstacle;
                colObj.isStatic = true;

                bool infernalColumn = roomData.levelIndex == 6 && theme != null && theme.infernoColumnPrefab != null;
                float obstacleHeight = infernalColumn ? WallTierCount * WallTierHeight : ObstacleHeight;
                var box = colObj.AddComponent<BoxCollider>();
                box.center = Vector3.up * (obstacleHeight * 0.5f);
                box.size = new Vector3(
                    infernalColumn ? Mathf.Max(obs.size.x, 1.8f) : obs.size.x,
                    obstacleHeight,
                    infernalColumn ? Mathf.Max(obs.size.y, 1.8f) : obs.size.y);

                var mod = colObj.AddComponent<NavMeshModifier>();
                mod.overrideArea = true;
                mod.area = 1; // Not Walkable

                var visualPrefab = infernalColumn ? theme.infernoColumnPrefab : GetObstaclePrefab(obs.kind);
                if (visualPrefab != null)
                {
                    int rows = infernalColumn ? 1 : Mathf.Max(1, obs.pillarRows);
                    int columns = infernalColumn ? 1 : Mathf.Max(1, obs.pillarColumns);
                    for (int row = 0; row < rows; row++)
                    {
                        for (int column = 0; column < columns; column++)
                        {
                            var vis = Instantiate(visualPrefab, colObj.transform, false);
                            vis.name = infernalColumn ? visualPrefab.name : $"Pillar_{row}_{column}";
                            vis.transform.localPosition = new Vector3(
                                (column - (columns - 1) * 0.5f) * PillarSpacing,
                                0f,
                                (row - (rows - 1) * 0.5f) * PillarSpacing);
                            vis.transform.localScale = infernalColumn
                                ? new Vector3(0.4f, 1.46f, 0.4f)
                                : new Vector3(1.1f, ObstacleHeight / 2f, 1.1f);
                            StripNonStaticColliders(vis);
                            if (infernalColumn) AlignBottomTo(vis.transform, 0f);
                        }
                    }
                }
                if (infernalColumn)
                {
                    placedDecorationBounds.Add(box.bounds);
                    floorDecorationBounds.Add(box.bounds);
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
            BuildRoomPillars(parent, roomData);
        }

        void BuildRoomPillars(Transform parent, DungeonRoom roomData)
        {
            if (theme == null || theme.cornerPillarPrefab == null) return;
            float ts = settings.tileSize;
            var corners = new[]
            {
                (new Vector2Int(roomData.x, roomData.y), new Vector3(roomData.x * ts + 0.35f, 0f, roomData.y * ts + 0.35f)),
                (new Vector2Int(roomData.x + roomData.width - 1, roomData.y), new Vector3((roomData.x + roomData.width) * ts - 0.35f, 0f, roomData.y * ts + 0.35f)),
                (new Vector2Int(roomData.x, roomData.y + roomData.height - 1), new Vector3(roomData.x * ts + 0.35f, 0f, (roomData.y + roomData.height) * ts - 0.35f)),
                (new Vector2Int(roomData.x + roomData.width - 1, roomData.y + roomData.height - 1), new Vector3((roomData.x + roomData.width) * ts - 0.35f, 0f, (roomData.y + roomData.height) * ts - 0.35f)),
            };
            for (int i = 0; i < corners.Length; i++)
            {
                wallPillarCells.Add(corners[i].Item1);
                SpawnRoomPillar(parent, roomData, $"CornerPillar_{i}", corners[i].Item2);
            }

            var sideCandidates = new List<(Vector2Int cell, Vector3 position)>();
            for (int x = roomData.x + 1; x < roomData.x + roomData.width - 1; x++)
            {
                sideCandidates.Add((new Vector2Int(x, roomData.y),
                    new Vector3((x + 0.5f) * ts, 0f, roomData.y * ts + 0.35f)));
                sideCandidates.Add((new Vector2Int(x, roomData.y + roomData.height - 1),
                    new Vector3((x + 0.5f) * ts, 0f, (roomData.y + roomData.height) * ts - 0.35f)));
            }
            for (int y = roomData.y + 1; y < roomData.y + roomData.height - 1; y++)
            {
                sideCandidates.Add((new Vector2Int(roomData.x, y),
                    new Vector3(roomData.x * ts + 0.35f, 0f, (y + 0.5f) * ts)));
                sideCandidates.Add((new Vector2Int(roomData.x + roomData.width - 1, y),
                    new Vector3((roomData.x + roomData.width) * ts - 0.35f, 0f, (y + 0.5f) * ts)));
            }

            var sideCenters = new[]
            {
                new Vector2(roomData.x + roomData.width * 0.5f, roomData.y),
                new Vector2(roomData.x + roomData.width * 0.5f, roomData.y + roomData.height - 1),
                new Vector2(roomData.x, roomData.y + roomData.height * 0.5f),
                new Vector2(roomData.x + roomData.width - 1, roomData.y + roomData.height * 0.5f),
            };
            for (int side = 0; side < sideCenters.Length; side++)
            {
                if (HasDoorwayOnWall(roomData, side)) continue;
                int wallIndex = side == 0 ? roomData.y
                    : side == 1 ? roomData.y + roomData.height - 1
                    : side == 2 ? roomData.x
                    : roomData.x + roomData.width - 1;
                var candidates = sideCandidates
                    .Where(item => (side < 2 ? item.cell.y : item.cell.x) == wallIndex
                        && !IsPillarAlignedWithDoorway(roomData, side, item.cell))
                    .OrderBy(item => ((Vector2)item.cell - sideCenters[side]).sqrMagnitude)
                    .ToList();
                if (candidates.Count > 0)
                {
                    var selected = candidates[0];
                    Vector3 position = selected.position;
                    if (!HasDoorwayOnWall(roomData, side))
                    {
                        if (side < 2)
                            position.x = sideCenters[side].x * ts;
                        else
                            position.z = sideCenters[side].y * ts;
                    }
                    wallPillarCells.Add(selected.cell);
                    SpawnRoomPillar(parent, roomData, $"WallPillar_Side_{side}", position);
                }
            }
        }

        void SpawnRoomPillar(Transform parent, DungeonRoom room, string name, Vector3 position)
        {
            if (room.levelIndex != 6 || theme.infernoColumnPrefab == null)
            {
                SpawnWallPillar(parent, name, position);
                return;
            }

            var pillarRoot = new GameObject(name);
            pillarRoot.transform.SetParent(parent, false);
            pillarRoot.transform.position = position;
            var pillar = Instantiate(theme.infernoColumnPrefab, pillarRoot.transform, false);
            pillar.name = "ColumnBig_001";
            pillar.transform.localPosition = Vector3.zero;
            pillar.transform.localRotation = Quaternion.identity;
            pillar.transform.localScale = new Vector3(0.4f, 1.46f, 0.4f);
            StripNonStaticColliders(pillar);
            AlignBottomTo(pillarRoot.transform, 0f);
            SetStaticRecursively(pillarRoot.transform, true);
            ConfigurePhysicalDecoration(pillarRoot);
            var bounds = GetWorldRendererBounds(pillarRoot.transform);
            if (bounds.HasValue)
            {
                placedDecorationBounds.Add(bounds.Value);
                floorDecorationBounds.Add(bounds.Value);
            }
        }

        static bool HasDoorwayOnWall(DungeonRoom room, int side)
        {
            foreach (var doorway in room.doorways)
            {
                if (side == 0 && doorway.cell.y == room.y - 1) return true;
                if (side == 1 && doorway.cell.y == room.y + room.height) return true;
                if (side == 2 && doorway.cell.x == room.x - 1) return true;
                if (side == 3 && doorway.cell.x == room.x + room.width) return true;
            }
            return false;
        }

        static bool IsPillarAlignedWithDoorway(DungeonRoom room, int side, Vector2Int cell)
        {
            foreach (var doorway in room.doorways)
            {
                bool sameWall = side switch
                {
                    0 => doorway.cell.y == room.y - 1,
                    1 => doorway.cell.y == room.y + room.height,
                    2 => doorway.cell.x == room.x - 1,
                    _ => doorway.cell.x == room.x + room.width
                };
                if (!sameWall) continue;

                if (side < 2 && doorway.cell.x == cell.x) return true;
                if (side >= 2 && doorway.cell.y == cell.y) return true;
            }
            return false;
        }

        void SpawnWallPillar(Transform parent, string name, Vector3 position)
        {
            var pillarRoot = new GameObject(name);
            pillarRoot.transform.SetParent(parent, false);
            pillarRoot.transform.position = position;
            for (int tier = 0; tier < WallTierCount; tier++)
            {
                var pillar = Instantiate(theme.cornerPillarPrefab, pillarRoot.transform, false);
                pillar.name = $"Pillar_Tier_{tier + 1}";
                pillar.transform.localPosition = Vector3.up * (WallTierHeight * tier);
                pillar.transform.localRotation = Quaternion.identity;
                pillar.transform.localScale = new Vector3(1.5f, 1f, 1.5f);
                StripNonStaticColliders(pillar);
            }
            ConfigurePhysicalDecoration(pillarRoot);
            var bounds = GetWorldRendererBounds(pillarRoot.transform);
            if (bounds.HasValue)
            {
                placedDecorationBounds.Add(bounds.Value);
                floorDecorationBounds.Add(bounds.Value);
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
                    var prop = SpawnDecoration(theme.deadEndDecorPrefab, trapObj.transform,
                        pos + new Vector3(0.9f, 0f, 0.9f), Quaternion.identity, 1f,
                        addCollider: false, bottomY: 0f);
                    if (prop == null) continue;
                    prop.name = "WarningCandle";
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

        void BuildInfernalBossArena()
        {
            if (theme == null || theme.infernoWellPrefab == null || theme.infernoTowerPrefab == null)
                return;

            var bossRoom = Layout.Rooms.FirstOrDefault(room => room.levelIndex == 6);
            var bossRoot = RoomRoots.FirstOrDefault(room => room.levelIndex == 6);
            if (bossRoom == null || bossRoot == null) return;

            var arenaRoot = new GameObject("InfernoBossArena").transform;
            arenaRoot.SetParent(bossRoot.transform, false);
            Vector3 center = Layout.GridToWorldCenter(bossRoom.altarCell.x, bossRoom.altarCell.y);

            SpawnArenaProp(theme.infernoWellPrefab, arenaRoot, center, Quaternion.identity,
                Vector3.one * 1.15f, addCollider: true);
            SpawnArenaProp(theme.infernoTowerPrefab, arenaRoot, center, Quaternion.identity,
                Vector3.one * 0.2f, addCollider: false, rejectPropOverlap: false);

            if (theme.infernoHornPrefab != null)
            {
                float sideDistance = bossRoom.width * settings.tileSize * 0.5f - 3.2f;
                foreach (int side in new[] { 1, -1 })
                {
                    bool placed = false;
                    foreach (float distance in new[]
                             {
                                 sideDistance,
                                 sideDistance - 0.6f,
                                 sideDistance - 1.2f,
                                 sideDistance - 1.8f
                             })
                    {
                        foreach (float zOffset in new[] { 0f, 2f, -2f, 4f, -4f, 6f, -6f })
                        {
                            Vector3 position = center + Vector3.right * (side * distance) + Vector3.forward * zOffset;
                            Vector3 tipDirection = center - position;
                            tipDirection.y = 0f;
                            tipDirection = tipDirection.normalized * 0.8f + Vector3.up * 0.6f;
                            Quaternion rotation = Quaternion.FromToRotation(Vector3.up, tipDirection.normalized);
                            if (SpawnArenaProp(theme.infernoHornPrefab, arenaRoot, position, rotation,
                                    new Vector3(0.3f, 0.45f, 0.3f), addCollider: true, bottomY: -0.08f) != null)
                            {
                                placed = true;
                                break;
                            }
                        }
                        if (placed) break;
                    }
                }
            }

            if (theme.infernoStairsPrefab != null)
            {
                var placedStairs = new List<GameObject>();
                foreach (float baseAngle in new[] { 60f, 180f, 300f, 0f, 120f, 240f })
                {
                    if (placedStairs.Count >= 3) break;
                    GameObject stairs = null;
                    for (int attempt = 0; attempt < 6 && stairs == null; attempt++)
                    {
                        float angle = baseAngle + attempt * 12f;
                        Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                        Vector3 position = center + radial * 6.1f;
                        stairs = SpawnArenaProp(theme.infernoStairsPrefab, arenaRoot, position,
                            Quaternion.LookRotation(-radial, Vector3.up), Vector3.one * 0.19f, addCollider: true);
                    }
                    if (stairs != null) placedStairs.Add(stairs);
                }
            }

            if (theme.infernoCliffPrefabs != null && theme.infernoCliffPrefabs.Length > 0)
            {
                foreach (float baseAngle in new[] { 0f, 120f, 240f })
                {
                    for (int attempt = 0; attempt < 12; attempt++)
                    {
                        float angle = baseAngle + attempt * 12f;
                        Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                        Vector3 position = center + radial * 7.9f;
                        var cliff = theme.infernoCliffPrefabs[
                            (Mathf.RoundToInt(baseAngle / 120f) + attempt) % theme.infernoCliffPrefabs.Length];
                        if (SpawnArenaProp(cliff, arenaRoot, position, Quaternion.LookRotation(-radial, Vector3.up),
                                Vector3.one * 0.01f, addCollider: false) != null)
                            break;
                    }
                }
            }

        }

        GameObject SpawnArenaProp(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation,
            Vector3 scale, bool addCollider, bool recordBounds = true, bool rejectPropOverlap = true,
            float bottomY = 0f)
        {
            if (prefab == null) return null;
            var prop = Instantiate(prefab, position, rotation, parent);
            prop.transform.localScale = scale;
            StripNonStaticColliders(prop);
            AlignBottomTo(prop.transform, bottomY);

            var bounds = GetWorldRendererBounds(prop.transform);
            if (bounds.HasValue && OverlapsAnyTrap(bounds.Value))
            {
                DestroyUnplacedDecoration(prop);
                return null;
            }
            if (bounds.HasValue && rejectPropOverlap
                && Overlaps(bounds.Value, placedDecorationBounds, 0.08f))
            {
                DestroyUnplacedDecoration(prop);
                return null;
            }

            SetStaticRecursively(prop.transform, true);
            if (addCollider) ConfigurePhysicalDecoration(prop);
            bounds = GetWorldRendererBounds(prop.transform);
            if (bounds.HasValue)
            {
                if (recordBounds) placedDecorationBounds.Add(bounds.Value);
                floorDecorationBounds.Add(bounds.Value);
            }
            return prop;
        }

        bool OverlapsAnyTrap(Bounds bounds)
        {
            foreach (var trap in levelRoot.GetComponentsInChildren<DungeonTrap>(true))
            {
                var trigger = trap.GetComponent<BoxCollider>();
                if (trigger != null && trigger.bounds.Intersects(bounds)) return true;
            }
            return false;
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
            var floorCandles = theme.floorCandlePrefabs != null
                ? theme.floorCandlePrefabs.Where(prefab => prefab != null).ToArray()
                : new GameObject[0];
            if (floorCandles.Length == 0 && theme.floorCandlePrefab != null)
                floorCandles = new[] { theme.floorCandlePrefab };
            if ((wallDecor == null || wallDecor.Length == 0) && (floorDecor == null || floorDecor.Length == 0)
                && (roomEdgeDecor == null || roomEdgeDecor.Length == 0) && floorCandles.Length == 0)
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
                        rng.NextDouble() < 0.5 && HasDecorClearance(cell, wallDecorCells, 1)
                        && PlaceCorridorWallDecor(dressingRoot, cell, wallDecor, rng))
                    {
                        wallDecorCells.Add(cell);
                    }

                    if (floorDecor != null && floorDecor.Length > 0 &&
                        rng.NextDouble() < 0.18 && HasDecorClearance(cell, floorDecorCells, 1) &&
                        !NearTrap(cell, 1) && !Layout.DeadEndTips.Contains(cell)
                        && PlaceCorridorFloorDecor(dressingRoot, cell, floorDecor, rng))
                    {
                        floorDecorCells.Add(cell);
                    }
                }
            }

            if (roomEdgeDecor != null && roomEdgeDecor.Length > 0)
                PlaceRoomEdgeDecor(dressingRoot, roomEdgeDecor, rng);
            if (wallDecor != null && wallDecor.Length > 0)
                PlaceRoomWallDecor(dressingRoot, wallDecor, rng);
            if (floorCandles.Length > 0)
                PlaceFloorCandles(dressingRoot, floorCandles, rng);
        }

        void PlaceFloorCandles(Transform parent, GameObject[] prefabs, System.Random rng)
        {
            var candidates = new List<(Vector2Int cell, Vector3 position, Quaternion rotation)>();
            var occupied = new List<Vector2Int>();
            float ts = settings.tileSize;
            int floorCellCount = Layout.Grid.Cast<TileType>()
                .Count(tile => tile == TileType.Corridor || tile == TileType.Floor);
            for (int x = 0; x < settings.mapWidth; x++)
            {
                for (int y = 0; y < settings.mapHeight; y++)
                {
                    var tile = Layout.Grid[x, y];
                    if (tile != TileType.Corridor && tile != TileType.Floor) continue;

                    var cell = new Vector2Int(x, y);
                    if (!IsCandleCellAvailable(cell)) continue;

                    bool infernal = Layout.Rooms.Any(room => room.levelIndex == 6 && room.Contains(cell));
                    float scatter = infernal ? 0.35f : ts * 0.32f;
                    Vector3 position = Layout.GridToWorldCenter(x, y)
                        + new Vector3(RandomRange(rng, -scatter, scatter), 0f,
                            RandomRange(rng, -scatter, scatter));
                    candidates.Add((cell, position,
                        Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f)));
                }
            }

            var shuffledCandidates = candidates.OrderBy(_ => rng.Next()).ToList();
            float coverage = 0.32f + (float)rng.NextDouble() * 0.06f;
            int targetCandles = Mathf.Min(shuffledCandidates.Count, Mathf.RoundToInt(floorCellCount * coverage));
            foreach (var candidate in shuffledCandidates)
            {
                if (occupied.Count >= targetCandles) break;
                if (!HasDecorClearance(candidate.cell, occupied, 0)) continue;

                var prefab = prefabs[rng.Next(prefabs.Length)];
                if (SpawnFloorCandle(prefab, parent, candidate.position, candidate.rotation, candidate.cell, rng))
                    occupied.Add(candidate.cell);
            }
        }

        bool SpawnFloorCandle(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation,
            Vector2Int cell, System.Random rng)
        {
            var candle = SpawnDecoration(prefab, parent, position, rotation, RandomRange(rng, 0.9f, 1.1f),
                addCollider: false, bottomY: 0f, floorOccupancy: true, rejectFloorOverlap: true);
            if (candle == null) return false;
            if (Layout.Rooms.Any(room => room.levelIndex == 6 && room.Contains(cell)))
                SpawnInfernoGrass(parent, position, rng);
            Color color = RandomCandleColor(rng);
            foreach (var light in candle.GetComponentsInChildren<Light>(true))
            {
                light.color = color;
                light.intensity = RandomRange(rng, 0.32f, 0.52f);
                light.range = RandomRange(rng, 1.8f, 2.6f);
                light.shadows = LightShadows.None;
                light.lightmapBakeType = LightmapBakeType.Realtime;
            }
            foreach (var particles in candle.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = particles.main;
                main.startColor = color;
            }
            return true;
        }

        void SpawnInfernoGrass(Transform parent, Vector3 position, System.Random rng)
        {
            var grassPrefabs = theme.infernoGrassPrefabs;
            if (grassPrefabs == null || grassPrefabs.Length == 0) return;
            var prefab = grassPrefabs[rng.Next(grassPrefabs.Length)];
            var grass = Instantiate(prefab, position, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), parent);
            grass.name = $"InfernoGrass_{prefab.name}";
            grass.transform.localScale = Vector3.one * RandomRange(rng, 0.85f, 1.15f);
            StripNonStaticColliders(grass);
            AlignBottomTo(grass.transform, 0f);
        }

        static Color RandomCandleColor(System.Random rng)
        {
            double roll = rng.NextDouble();
            if (roll < 0.54) return new Color(1f, 0.88f, 0.76f);
            if (roll < 0.78) return new Color(1f, 0.82f, 0.77f);
            if (roll < 0.9) return new Color(0.86f, 0.88f, 1f);
            if (roll < 0.97) return new Color(0.93f, 0.86f, 1f);
            return new Color(0.88f, 0.82f, 0.98f);
        }

        static float RandomRange(System.Random rng, float min, float max) =>
            min + (float)rng.NextDouble() * (max - min);

        bool IsCandleCellAvailable(Vector2Int cell)
        {
            if (NearTrap(cell, 0) || Layout.DeadEndTips.Contains(cell))
                return false;
            foreach (var room in Layout.Rooms)
            {
                if (!room.Contains(cell)) continue;
                if (room.obstacles.Any(obstacle => obstacle.cell == cell)
                    || room.enemySpawnCells.Contains(cell)
                    || room.playerSpawnCell == cell
                    || room.altarCell == cell
                    || NearDoorway(room, cell))
                    return false;
            }
            return true;
        }

        bool PlaceCorridorWallDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            if (IsWallFixtureCell(cell)) return false;
            var walls = new List<(Vector3 position, Vector3 normal)>();
            float ts = settings.tileSize;
            Vector3 center = Layout.GridToWorldCenter(cell.x, cell.y);
            if (IsWall(cell.x, cell.y + 1))
                walls.Add((new Vector3(center.x, 0f, (cell.y + 1) * ts - 0.22f), Vector3.back));
            if (IsWall(cell.x, cell.y - 1))
                walls.Add((new Vector3(center.x, 0f, cell.y * ts + 0.22f), Vector3.forward));
            if (IsWall(cell.x + 1, cell.y))
                walls.Add((new Vector3((cell.x + 1) * ts - 0.22f, 0f, center.z), Vector3.left));
            if (IsWall(cell.x - 1, cell.y))
                walls.Add((new Vector3(cell.x * ts + 0.22f, 0f, center.z), Vector3.right));
            if (walls.Count == 0) return false;

            var wall = walls[rng.Next(walls.Count)];
            var prefab = prefabs[rng.Next(prefabs.Length)];
            wall.position.y = rng.NextDouble() < 0.3 ? 8.2f : 2f;
            if (NearTrap(cell, 1)) return false;
            return SpawnDecoration(prefab, parent, wall.position, WallDecorRotation(prefab, wall.normal),
                0.8f + (float)rng.NextDouble() * 0.2f, rejectDecorationOverlap: true) != null;
        }

        static Quaternion WallDecorRotation(GameObject prefab, Vector3 normal)
        {
            var rotation = Quaternion.LookRotation(normal, Vector3.up);
            return prefab != null && prefab.name.StartsWith("BannerHanging")
                ? rotation * Quaternion.Euler(90f, 0f, 0f)
                : rotation;
        }

        bool PlaceCorridorFloorDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            float ts = settings.tileSize;
            Vector3 center = Layout.GridToWorldCenter(cell.x, cell.y);
            var sides = new List<Vector2Int>();
            if (IsWall(cell.x, cell.y + 1)) sides.Add(Vector2Int.up);
            if (IsWall(cell.x, cell.y - 1)) sides.Add(Vector2Int.down);
            if (IsWall(cell.x + 1, cell.y)) sides.Add(Vector2Int.right);
            if (IsWall(cell.x - 1, cell.y)) sides.Add(Vector2Int.left);
            if (sides.Count == 0) return false;

            Vector2Int side = sides[rng.Next(sides.Count)];
            Vector3 offset = new Vector3(side.x, 0f, side.y) * (ts * 0.16f);
            return SpawnDecoration(prefabs[rng.Next(prefabs.Length)], parent, center + offset,
                Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f), 0.8f + (float)rng.NextDouble() * 0.2f,
                bottomY: 0f, floorOccupancy: true, rejectFloorOverlap: true, rejectDecorationOverlap: true,
                movable: true) != null;
        }

        void PlaceRoomWallDecor(Transform parent, GameObject[] prefabs, System.Random rng)
        {
            float ts = settings.tileSize;
            foreach (var room in Layout.Rooms)
            {
                if (room.levelIndex == 6) continue;
                for (int x = room.x + 1; x < room.x + room.width - 1; x += 2)
                {
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(x, room.y);
                        if (IsWall(x, room.y - 1) && !NearDoorway(room, cell)
                            && !IsWallFixtureCell(cell) && !NearTrap(cell, 1))
                        {
                            var prefab = prefabs[rng.Next(prefabs.Length)];
                            SpawnDecoration(prefab, parent,
                                new Vector3((x + 0.5f) * ts, rng.NextDouble() < 0.3 ? 8.2f : 2f, room.y * ts + 0.22f),
                                WallDecorRotation(prefab, Vector3.forward), 0.9f, rejectDecorationOverlap: true);
                        }
                    }
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(x, room.y + room.height - 1);
                        if (IsWall(x, room.y + room.height) && !NearDoorway(room, cell)
                            && !IsWallFixtureCell(cell) && !NearTrap(cell, 1))
                        {
                            var prefab = prefabs[rng.Next(prefabs.Length)];
                            SpawnDecoration(prefab, parent,
                                new Vector3((x + 0.5f) * ts, rng.NextDouble() < 0.3 ? 8.2f : 2f, (room.y + room.height) * ts - 0.22f),
                                WallDecorRotation(prefab, Vector3.back), 0.9f, rejectDecorationOverlap: true);
                        }
                    }
                }

                for (int y = room.y + 1; y < room.y + room.height - 1; y += 2)
                {
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(room.x, y);
                        if (IsWall(room.x - 1, y) && !NearDoorway(room, cell)
                            && !IsWallFixtureCell(cell) && !NearTrap(cell, 1))
                        {
                            var prefab = prefabs[rng.Next(prefabs.Length)];
                            SpawnDecoration(prefab, parent,
                                new Vector3(room.x * ts + 0.22f, rng.NextDouble() < 0.3 ? 8.2f : 2f, (y + 0.5f) * ts),
                                WallDecorRotation(prefab, Vector3.right), 0.9f, rejectDecorationOverlap: true);
                        }
                    }
                    if (rng.NextDouble() < 0.62)
                    {
                        var cell = new Vector2Int(room.x + room.width - 1, y);
                        if (IsWall(room.x + room.width, y) && !NearDoorway(room, cell)
                            && !IsWallFixtureCell(cell) && !NearTrap(cell, 1))
                        {
                            var prefab = prefabs[rng.Next(prefabs.Length)];
                            SpawnDecoration(prefab, parent,
                                new Vector3((room.x + room.width) * ts - 0.22f, rng.NextDouble() < 0.3 ? 8.2f : 2f, (y + 0.5f) * ts),
                                WallDecorRotation(prefab, Vector3.left), 0.9f, rejectDecorationOverlap: true);
                        }
                    }
                }
            }
        }

        void PlaceRoomEdgeDecor(Transform parent, GameObject[] prefabs, System.Random rng)
        {
            float ts = settings.tileSize;
            foreach (var room in Layout.Rooms)
            {
                if (room.levelIndex == 6) continue;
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

                int placed = 0;
                foreach (var candidate in candidates.OrderBy(_ => rng.Next()))
                {
                    var cell = candidate.cell;
                    if (Layout.Grid[cell.x, cell.y] != TileType.Floor
                        || NearDoorway(room, cell)
                        || IsWallFixtureCell(cell)
                        || room.obstacles.Any(obstacle => obstacle.cell == cell)
                        || room.enemySpawnCells.Contains(cell)
                        || room.playerSpawnCell == cell
                        || NearTrap(cell, 0))
                        continue;

                    var prefab = placed == 0 && theme.alchemyTablePrefab != null
                        ? theme.alchemyTablePrefab
                        : placed == 1 && theme.bookshelfPrefab != null
                            ? theme.bookshelfPrefab
                            : prefabs[(room.levelIndex * 3 + placed + cell.x + cell.y) % prefabs.Length];
                    float scale = 0.85f + (float)rng.NextDouble() * 0.2f;
                    Vector3 wallPoint = RoomWallPoint(room, cell, candidate.inward, ts);
                    var decoration = SpawnDecoration(prefab, parent, wallPoint, Quaternion.LookRotation(candidate.inward), scale,
                        bottomY: 0f, floorOccupancy: true,
                        backWallPoint: wallPoint, wallInward: candidate.inward, movable: true);
                    if (decoration == null) continue;

                    if ((prefab == theme.alchemyTablePrefab || prefab.name.Contains("Table"))
                        && theme.tabletopDecorPrefabs != null && theme.tabletopDecorPrefabs.Length > 0)
                        PlaceTabletopProps(decoration.transform, theme.tabletopDecorPrefabs, rng);
                    placed++;
                }

                if (placed >= 2 || prefabs.Length == 0) continue;
                var fallbackCells = new List<(Vector2Int cell, Vector3 inward)>();
                for (int x = room.x + 1; x < room.x + room.width - 1; x++)
                {
                    for (int y = room.y + 1; y < room.y + room.height - 1; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (Layout.Grid[x, y] != TileType.Floor || NearDoorway(room, cell)
                            || NearTrap(cell, 1) || room.obstacles.Any(obstacle => obstacle.cell == cell)
                            || room.enemySpawnCells.Contains(cell) || room.playerSpawnCell == cell
                            || room.altarCell == cell)
                            continue;

                        int[] edgeDistances =
                        {
                            y - room.y,
                            room.y + room.height - 1 - y,
                            x - room.x,
                            room.x + room.width - 1 - x
                        };
                        int side = System.Array.IndexOf(edgeDistances, edgeDistances.Min());
                        Vector3 inward = side switch
                        {
                            0 => Vector3.forward,
                            1 => Vector3.back,
                            2 => Vector3.right,
                            _ => Vector3.left
                        };
                        fallbackCells.Add((cell, inward));
                    }
                }

                foreach (var candidate in fallbackCells.OrderBy(_ => rng.Next()))
                {
                    Vector3 position = Layout.GridToWorldCenter(candidate.cell.x, candidate.cell.y)
                        + candidate.inward * (settings.tileSize * 0.2f);
                    var prefab = prefabs[(room.levelIndex + placed) % prefabs.Length];
                    var decoration = SpawnDecoration(prefab, parent, position,
                        Quaternion.LookRotation(candidate.inward), 0.7f, bottomY: 0f,
                        floorOccupancy: true, rejectFloorOverlap: true, rejectDecorationOverlap: true,
                        movable: true);
                    if (decoration == null) continue;
                    if (prefab.name.Contains("Table") && theme.tabletopDecorPrefabs != null
                        && theme.tabletopDecorPrefabs.Length > 0)
                        PlaceTabletopProps(decoration.transform, theme.tabletopDecorPrefabs, rng);
                    placed++;
                    if (placed >= 2) break;
                }
            }
        }

        static Vector3 RoomWallPoint(DungeonRoom room, Vector2Int cell, Vector3 inward, float tileSize)
        {
            var point = new Vector3((cell.x + 0.5f) * tileSize, 0f, (cell.y + 0.5f) * tileSize);
            if (inward.z > 0f) point.z = room.y * tileSize;
            else if (inward.z < 0f) point.z = (room.y + room.height) * tileSize;
            else if (inward.x > 0f) point.x = room.x * tileSize;
            else point.x = (room.x + room.width) * tileSize;
            return point + inward * 0.05f;
        }

        bool IsWallFixtureCell(Vector2Int cell) => wallPillarCells.Contains(cell);

        void PlaceTabletopProps(Transform table, GameObject[] prefabs, System.Random rng)
        {
            var tableRenderer = table.GetComponentInChildren<MeshRenderer>();
            if (tableRenderer == null) return;

            Bounds bounds = tableRenderer.bounds;
            float top = bounds.max.y + 0.025f;
            int count = rng.Next(2, 5);
            var placedOnTable = new List<Bounds>();
            for (int i = 0; i < count; i++)
            {
                var prefab = prefabs[rng.Next(prefabs.Length)];
                if (prefab == null) continue;
                Vector3 position = new Vector3(
                    RandomRange(rng, bounds.center.x - bounds.extents.x * 0.45f, bounds.center.x + bounds.extents.x * 0.45f),
                    top,
                    RandomRange(rng, bounds.center.z - bounds.extents.z * 0.45f, bounds.center.z + bounds.extents.z * 0.45f));
                var prop = SpawnDecoration(prefab, table, position, Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f),
                    RandomRange(rng, 0.3f, 0.48f), bottomY: top);
                if (prop == null) continue;

                var propBounds = GetWorldRendererBounds(prop.transform);
                if (propBounds.HasValue && Overlaps(propBounds.Value, placedOnTable, 0.015f))
                {
                    if (placedDecorationBounds.Count > 0) placedDecorationBounds.RemoveAt(placedDecorationBounds.Count - 1);
                    foreach (var collider in prop.GetComponentsInChildren<Collider>(true))
                        collider.enabled = false;
                    DestroyUnplacedDecoration(prop);
                    continue;
                }
                if (propBounds.HasValue) placedOnTable.Add(propBounds.Value);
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

        GameObject SpawnDecoration(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation, float scale,
            bool addCollider = true, float? bottomY = null, bool floorOccupancy = false,
            bool rejectFloorOverlap = false, bool rejectDecorationOverlap = false,
            Vector3? backWallPoint = null, Vector3? wallInward = null, bool movable = false)
        {
            if (prefab == null) return null;
            var decoration = Instantiate(prefab, position, rotation, parent);
            StripNonStaticColliders(decoration);
            decoration.transform.localScale = Vector3.one * scale;

            if (bottomY.HasValue)
                AlignBottomTo(decoration.transform, bottomY.Value);
            if (backWallPoint.HasValue && wallInward.HasValue)
                AlignBackToWall(decoration.transform, backWallPoint.Value, wallInward.Value);

            var bounds = GetWorldRendererBounds(decoration.transform);
            if (bounds.HasValue && rejectDecorationOverlap
                && Overlaps(bounds.Value, placedDecorationBounds, 0.06f))
            {
                DestroyUnplacedDecoration(decoration);
                return null;
            }
            if (bounds.HasValue && rejectFloorOverlap
                && OverlapsOnFloor(bounds.Value, floorDecorationBounds, 0.12f))
            {
                DestroyUnplacedDecoration(decoration);
                return null;
            }

            if (addCollider)
            {
                ConfigurePhysicalDecoration(decoration);
                if (movable) ConfigureMovableDecoration(decoration);
            }

            bounds = GetWorldRendererBounds(decoration.transform);
            if (bounds.HasValue)
            {
                if (addCollider) placedDecorationBounds.Add(bounds.Value);
                if (floorOccupancy) floorDecorationBounds.Add(bounds.Value);
            }
            return decoration;
        }

        static void DestroyUnplacedDecoration(GameObject decoration)
        {
            if (Application.isPlaying) Destroy(decoration);
            else DestroyImmediate(decoration);
        }

        static void AlignBottomTo(Transform root, float y)
        {
            var bounds = GetWorldRendererBounds(root);
            if (bounds.HasValue)
                root.position += Vector3.up * (y - bounds.Value.min.y);
        }

        static void AlignBackToWall(Transform root, Vector3 wallPoint, Vector3 inward)
        {
            if (inward.sqrMagnitude < 1e-6f || !TryGetLocalRendererBounds(root, out var localBounds))
                return;
            float backExtent = -localBounds.min.z * Mathf.Abs(root.lossyScale.z);
            Vector3 position = wallPoint + inward.normalized * (backExtent + 0.02f);
            position.y = root.position.y;
            root.position = position;
        }

        void ConfigurePhysicalDecoration(GameObject decoration)
        {
            StripNonStaticColliders(decoration);
            if (!TryGetLocalRendererBounds(decoration.transform, out var bounds))
                return;

            var box = decoration.AddComponent<BoxCollider>();
            box.center = bounds.center;
            box.size = bounds.size;
            SetLayerRecursively(decoration.transform, Layers.Obstacle);

            var modifier = decoration.GetComponent<NavMeshModifier>();
            if (modifier == null) modifier = decoration.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
        }

        static void ConfigureMovableDecoration(GameObject decoration)
        {
            SetStaticRecursively(decoration.transform, false);
            var body = decoration.GetComponent<Rigidbody>();
            if (body == null) body = decoration.AddComponent<Rigidbody>();
            body.mass = 30f;
            body.linearDamping = 2.5f;
            body.angularDamping = 2.5f;
            body.maxAngularVelocity = 3f;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            if (decoration.GetComponent<DungeonPhysicsProp>() == null)
                decoration.AddComponent<DungeonPhysicsProp>();
        }

        static void SetStaticRecursively(Transform root, bool isStatic)
        {
            root.gameObject.isStatic = isStatic;
            foreach (Transform child in root)
                SetStaticRecursively(child, isStatic);
        }

        static bool TryGetLocalRendererBounds(Transform root, out Bounds bounds)
        {
            bool found = false;
            bounds = default(Bounds);
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                    continue;

                var local = renderer.localBounds;
                for (int corner = 0; corner < 8; corner++)
                {
                    var point = new Vector3(
                        (corner & 1) == 0 ? local.min.x : local.max.x,
                        (corner & 2) == 0 ? local.min.y : local.max.y,
                        (corner & 4) == 0 ? local.min.z : local.max.z);
                    point = root.InverseTransformPoint(renderer.transform.TransformPoint(point));
                    if (!found)
                    {
                        bounds = new Bounds(point, Vector3.zero);
                        found = true;
                    }
                    else
                    {
                        bounds.Encapsulate(point);
                    }
                }
            }
            return found;
        }

        static Bounds? GetWorldRendererBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(true)
                .Where(renderer => !(renderer is ParticleSystemRenderer)
                    && !(renderer is LineRenderer) && !(renderer is TrailRenderer))
                .ToArray();
            if (renderers.Length == 0) return null;
            var bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        static bool Overlaps(Bounds candidate, List<Bounds> others, float padding)
        {
            candidate.Expand(padding * 2f);
            return others.Any(other => candidate.Intersects(other));
        }

        static bool OverlapsOnFloor(Bounds candidate, List<Bounds> others, float padding)
        {
            candidate.Expand(new Vector3(padding * 2f, 0f, padding * 2f));
            return others.Any(other =>
                candidate.min.x < other.max.x && candidate.max.x > other.min.x
                && candidate.min.z < other.max.z && candidate.max.z > other.min.z);
        }

        static void SetLayerRecursively(Transform root, int layer)
        {
            root.gameObject.layer = layer;
            foreach (Transform child in root)
                SetLayerRecursively(child, layer);
        }

        GameObject GetObstaclePrefab(ObstacleKind kind)
        {
            return theme != null ? theme.stonePillarPrefab : null;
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
