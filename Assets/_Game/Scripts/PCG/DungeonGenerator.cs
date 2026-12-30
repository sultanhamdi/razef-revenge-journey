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
        const float WallFace = 0.10f; // Wall_A spans -0.1 to +0.1 m about the grid edge.
        // The rounded foot can ride over a lip. Allow for radius (0.65 m), skin (0.08 m) and 0.07 m clearance.
        const float ObstacleHeight = PlayerController.JumpHeight
            + PlayerController.MaxAirJumps * PlayerController.AirJumpHeight + 0.8f;
        const float PillarSpacing = 0.95f;
        const int LargeCorridorCrystals = 2; // the large cluster carries a light, so keep it rare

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
            ReserveDoorApproaches();
            BuildWallTorches();
            BuildTraps();
            BuildInfernalBossArena();
            BuildHandmadeProps();
            BuildDungeonDressing();
            BuildDeadEndDecor();

            // Bake the open passages first. The moving panels only carve the live NavMesh.
            foreach (var room in RoomRoots)
            foreach (var door in room.doors)
                door.panel.GetComponent<NavMeshObstacle>().enabled = false;
            UnifiedNavSurface.BuildNavMesh();
            foreach (var room in RoomRoots)
            foreach (var door in room.doors)
                door.Close();

            Debug.Log($"[DungeonGenerator] Generated 7-room BSP dungeon (seed: {seed}, dead-ends: {Layout.DeadEndTips.Count}).");
            return true;
        }

        public void ClearDungeon()
        {
            RoomRoots.Clear();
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

        void ReserveDoorApproaches()
        {
            float ts = settings.tileSize;
            foreach (var room in Layout.Rooms)
            foreach (var door in room.doorways)
            {
                var outward = new Vector3(door.outwardDirection.x, 0f, door.outwardDirection.y);
                var center = Layout.GridToWorldCenter(door.cell.x, door.cell.y) - outward * ts;
                var approach = new Bounds(center + Vector3.up * 1.8f, new Vector3(ts, 3.6f, ts));
                placedDecorationBounds.Add(approach);
                floorDecorationBounds.Add(approach);
            }
        }

        static readonly Vector2Int[] Inward = { Vector2Int.up, Vector2Int.down, Vector2Int.right, Vector2Int.left };

        // Measure along a wall in world metres. Both lighting and furniture require a solid backing.
        bool WallAnchor(DungeonRoom room, int side, float along, out Vector3 point, out Vector3 inward)
        {
            float ts = settings.tileSize;
            var dir = Inward[side];
            inward = new Vector3(dir.x, 0f, dir.y);
            int index = Mathf.FloorToInt(along / ts);
            int x = side < 2 ? index : side == 2 ? room.x : room.x + room.width - 1;
            int y = side >= 2 ? index : side == 0 ? room.y : room.y + room.height - 1;
            point = Layout.GridToWorldCenter(x, y) - inward * (ts * 0.5f - WallFace);
            if (side < 2) point.x = along;
            else point.z = along;
            return room.Contains(x, y) && IsWall(x - dir.x, y - dir.y);
        }

        void BuildWallTorches()
        {
            if (theme == null || theme.torchPrefab == null || theme.wallPrefab == null) return;
            var torchRoot = new GameObject("WallTorches").transform;
            torchRoot.SetParent(levelRoot, false);
            foreach (var room in Layout.Rooms)
            for (int side = 0; side < 4; side++)
            foreach (float along in WallTorchOffsets(room, side))
                if (WallAnchor(room, side, along, out var point, out var inward))
                    PlaceWallTorch(torchRoot, point + Vector3.up * 4.2f, inward);
        }

        IEnumerable<float> WallTorchOffsets(DungeonRoom room, int side)
        {
            float tileSize = settings.tileSize;
            float length = (side < 2 ? room.width : room.height) * tileSize;
            float minimum = 1.7f;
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
            if (theme != null && theme.stonePillarPrefab != null)
            {
                if (theme.pillarBrazierPrefab == null)
                    Debug.LogWarning("[DungeonGenerator] Assign BrazierGem to the dungeon theme's Pillar Brazier Prefab.", theme);
                else if (!theme.pillarBrazierPrefab.TryGetComponent<PillarBrazier>(out _))
                    Debug.LogWarning("[DungeonGenerator] BrazierGem needs PillarBrazier to animate its gem.", theme.pillarBrazierPrefab);
            }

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

            panelObj.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var navObs = panelObj.AddComponent<NavMeshObstacle>();
            navObs.shape = NavMeshObstacleShape.Box;
            navObs.size = new Vector3(ts, gateHeight, 0.5f);
            navObs.carving = true;
            navObs.enabled = true;

            if (theme != null && theme.doorSlabPrefab != null)
            {
                var slab = Instantiate(theme.doorSlabPrefab, panelObj.transform, false);
                slab.name = "Slab";
                // GateWall is fitted to a 4 x 12 m arch, with its pivot at the sill and its relief facing the room (-Z).
                slab.transform.localPosition = Vector3.down * (gateHeight * 0.5f);
                slab.transform.localRotation = Quaternion.identity;
                slab.transform.localScale = new Vector3(ts / 4f, gateHeight / 12f, 1f);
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
            var pedestalBounds = new List<Bounds>();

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
                placedDecorationBounds.Add(box.bounds);
                floorDecorationBounds.Add(box.bounds);

                if (theme == null || theme.pillarBrazierPrefab == null || visualPrefab == null) continue;
                var top = pos + Vector3.up * obstacleHeight;
                if (infernalColumn)
                {
                    // Each ceiling-height column gets a short stone plinth on its inner face.
                    // The lava, crossings and spawn points are on the outer side of this row.
                    if (theme.stonePillarPrefab == null) continue;
                    var stand = Instantiate(theme.stonePillarPrefab, colObj.transform, false);
                    stand.name = "BrazierPedestal";
                    float direction = Mathf.Sign(roomData.Center.y - obs.cell.y);
                    stand.transform.localPosition = Vector3.forward * (direction * 1.42f);
                    stand.transform.localScale = new Vector3(1.24f, 0.45f, 1.24f);
                    AlignBottomTo(stand.transform, pos.y);
                    ConfigurePhysicalDecoration(stand);
                    var bounds = stand.GetComponent<BoxCollider>().bounds;
                    pedestalBounds.Add(bounds);
                    placedDecorationBounds.Add(bounds);
                    floorDecorationBounds.Add(bounds);
                    top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);
                }
                // Spawn the whole prefab even if the animation component is unavailable.
                var brazier = Instantiate(theme.pillarBrazierPrefab, top, Quaternion.identity, colObj.transform);
                if (brazier.TryGetComponent<PillarBrazier>(out var animation))
                    animation.Configure(roomData.levelIndex, i);
            }

            var coverRoot = new GameObject("CoverPoints").transform;
            coverRoot.SetParent(parent, false);
            for (int i = 0; i < roomData.coverPositions.Count; i++)
            {
                Vector2 p = roomData.coverPositions[i];
                var point = new Vector3(p.x, 0f, p.y);
                if (pedestalBounds.Any(b => b.SqrDistance(point) < 0.75f * 0.75f)) continue;
                var coverObj = new GameObject($"Cover_{i}");
                coverObj.transform.SetParent(coverRoot, false);
                coverObj.transform.position = point;
                coverObj.AddComponent<CoverPoint>();
            }
            // Corner pillars & perimeter dressing so rooms aren't bare.
            BuildRoomPillars(parent, roomData);
        }

        void BuildRoomPillars(Transform parent, DungeonRoom roomData)
        {
            if (theme == null || theme.cornerPillarPrefab == null) return;
            float ts = settings.tileSize;
            float x0 = roomData.x * ts, x1 = (roomData.x + roomData.width) * ts;
            float z0 = roomData.y * ts, z1 = (roomData.y + roomData.height) * ts;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? x0 + 0.35f : x1 - 0.35f, 0f,
                    i < 2 ? z0 + 0.35f : z1 - 0.35f);
                SpawnRoomPillar(parent, roomData, $"CornerPillar_{i}", corner);
                float mid = i < 2 ? (x0 + x1) / 2 : (z0 + z1) / 2;
                if (!HasDoorwayOnWall(roomData, i) && WallAnchor(roomData, i, mid, out var point, out var inward))
                    SpawnRoomPillar(parent, roomData, $"WallPillar_Side_{i}", point + inward * (0.35f - WallFace));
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

            if (theme.lavaMaterial != null && theme.steppingStoneMaterial != null && theme.steppingStoneMesh != null)
            {
                var moat = new GameObject("LavaMoat");
                moat.transform.SetParent(arenaRoot, false);
                moat.transform.position = center;
                moat.AddComponent<BossLava>().Build(bossRoom, settings.tileSize, theme, floorDecorationBounds);
            }

            // Keep the stairs against the well as one island, leaving a continuous path around it.
            SpawnArenaProp(theme.infernoWellPrefab, arenaRoot, center, Quaternion.identity, 0.86f, true);
            SpawnArenaProp(theme.infernoTowerPrefab, arenaRoot, center, Quaternion.identity, 0.2f, false);
            foreach (float angle in new[] { 32f, 180f, 328f })
            {
                Vector3 radial = Quaternion.Euler(0f, angle, 0f) * Vector3.forward;
                SpawnArenaProp(theme.infernoStairsPrefab, arenaRoot, center + radial * 2.95f,
                    Quaternion.LookRotation(-radial), 0.15f, true);
            }

            // Level_6 uses the authored base pivot and scale. Preserve its curved mesh collider
            // so the horn's overhang doesn't block the walkable floor underneath it.
            if (theme.infernoHornPrefab != null)
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var horn = Instantiate(theme.infernoHornPrefab, center + Vector3.right * (6f * side),
                        Quaternion.Euler(0f, side < 0 ? 180f : 0f, 0f), arenaRoot);
                    SetStaticRecursively(horn.transform, true);
                    SetLayerRecursively(horn.transform, Layers.Obstacle);
                    var modifier = horn.AddComponent<NavMeshModifier>();
                    modifier.overrideArea = true;
                    modifier.area = 1;
                    ReserveArenaProp(horn);
                }
            }

            // Put the crags on the dry bank by the corner columns, away from the crossings.
            var cliffs = theme.infernoCliffPrefabs;
            if (cliffs == null || cliffs.Length == 0) return;
            float bend = bossRoom.width * settings.tileSize * 0.5f - 1.45f;
            for (int i = 0; i < 4; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? -bend : bend, 0f, i < 2 ? -bend : bend);
                SpawnArenaProp(cliffs[i % cliffs.Length], arenaRoot, center + corner,
                    Quaternion.LookRotation(-corner), 0.006f, false);
            }
        }

        void SpawnArenaProp(GameObject prefab, Transform parent, Vector3 position, Quaternion rotation,
            float scale, bool solid)
        {
            if (prefab == null) return;
            var prop = Instantiate(prefab, position, rotation, parent);
            prop.transform.localScale = Vector3.one * scale;
            StripNonStaticColliders(prop);
            // These props use a box or no collision. Discard imported collision meshes
            // (including non-readable cliff meshes) before baking the runtime NavMesh.
            foreach (var collider in prop.GetComponentsInChildren<MeshCollider>(true))
                collider.sharedMesh = null;
            AlignBottomTo(prop.transform, 0f);
            SetStaticRecursively(prop.transform, true);
            if (solid) ConfigurePhysicalDecoration(prop);
            ReserveArenaProp(prop);
        }

        void ReserveArenaProp(GameObject prop)
        {
            var bounds = GetWorldRendererBounds(prop.transform);
            if (!bounds.HasValue) return;
            placedDecorationBounds.Add(bounds.Value);
            floorDecorationBounds.Add(bounds.Value);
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

        /// <summary>The team's own Blender models: the armillary sphere beside the Safe Room altar, mana crystals at
        /// the dead ends and along the corridor walls. Runs before the dressing with its own random stream, so
        /// the dressing keeps clear of them.</summary>
        void BuildHandmadeProps()
        {
            if (theme == null) return;
            var root = new GameObject("HandmadeProps").transform;
            root.SetParent(levelRoot, false);
            var rng = new System.Random(unchecked(seed ^ 0x51A7C3D9));

            var safeRoom = Layout.Rooms.FirstOrDefault(room => room.levelIndex == 0);
            if (theme.armillaryPrefab != null && safeRoom != null)
                SpawnDecoration(theme.armillaryPrefab, root, ArmillarySpot(safeRoom), Quaternion.identity, 1f,
                    bottomY: 0f, floorOccupancy: true);

            PlaceBossEntranceBraziers(root);

            var used = new List<Vector2Int>();
            foreach (var cell in Layout.DeadEndTips)
                if (!NearTrap(cell, 0) && PlaceCrystal(root, cell, theme.largeCrystalPrefab, 1f, rng))
                    used.Add(cell);

            var small = theme.smallCrystalPrefabs;
            if (small == null || small.Length == 0) return;
            var corridor = new List<Vector2Int>();
            for (int x = 0; x < settings.mapWidth; x++)
                for (int y = 0; y < settings.mapHeight; y++)
                    if (Layout.Grid[x, y] == TileType.Corridor) corridor.Add(new Vector2Int(x, y));

            int target = used.Count + Mathf.Max(3, corridor.Count / 5);
            int large = LargeCorridorCrystals;
            foreach (var cell in corridor.Where(c => !NearTrap(c, 1)).OrderBy(_ => rng.Next()).ToList())
            {
                if (used.Count >= target) break;
                if (!HasDecorClearance(cell, used, 1)) continue;
                var prefab = large > 0 ? theme.largeCrystalPrefab : small[rng.Next(small.Length)];
                if (!PlaceCrystal(root, cell, prefab, large > 0 ? 1f : RandomRange(rng, 0.9f, 1.15f), rng)) continue;
                used.Add(cell);
                large--;
            }
        }

        /// <summary>Diagonally beside the altar, off the walking lines: well to the side of the line from the player's spawn to
        /// the altar (or the altar hides it on entry), then as far as possible from the doors.</summary>
        Vector3 ArmillarySpot(DungeonRoom room)
        {
            const float Offset = 2.6f;
            var altar = Layout.GridToWorldCenter(room.altarCell.x, room.altarCell.y);
            var spawn = Layout.GridToWorldCenter(room.playerSpawnCell.x, room.playerSpawnCell.y);
            var view = (altar - spawn).normalized;
            var busy = room.doorways.Select(d => Layout.GridToWorldCenter(d.cell.x, d.cell.y)).Append(spawn).ToArray();
            return new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }
                .Select(s => altar + new Vector3(s.Item1 * Offset, 0f, s.Item2 * Offset))
                .OrderByDescending(p => Mathf.RoundToInt(Vector3.Cross(view, p - altar).magnitude * 10f))
                .ThenByDescending(p => busy.Min(b => (b - p).sqrMagnitude)).First();
        }

        void PlaceBossEntranceBraziers(Transform parent)
        {
            if (theme.brazierPrefab == null) return;

            // 1. Foreshadowing pair inside Level 5 flanking the exit gate toward the Boss Arena.
            var preBossRoom = Layout.Rooms.FirstOrDefault(room => room.levelIndex == 5);
            if (preBossRoom != null && preBossRoom.doorways != null && preBossRoom.doorways.Count > 0)
            {
                var exitToBoss = preBossRoom.doorways.Any(d => !d.isEntrance)
                    ? preBossRoom.doorways.First(d => !d.isEntrance)
                    : preBossRoom.doorways[0];
                PlaceFlankingBraziers(parent, preBossRoom, exitToBoss, faceIntoRoom: true);
            }

            // 2. Monumental pair inside Level 6 (Boss Arena) flanking the entrance gate.
            var bossRoom = Layout.Rooms.FirstOrDefault(room => room.levelIndex == 6);
            if (bossRoom != null && bossRoom.doorways != null && bossRoom.doorways.Count > 0)
            {
                var entrance = bossRoom.doorways.Any(d => d.isEntrance)
                    ? bossRoom.doorways.First(d => d.isEntrance)
                    : bossRoom.doorways[0];
                PlaceFlankingBraziers(parent, bossRoom, entrance, faceIntoRoom: false);
            }
        }

        void PlaceFlankingBraziers(Transform parent, DungeonRoom room, DoorwayCell doorway, bool faceIntoRoom)
        {
            float ts = settings.tileSize;
            Vector3 doorCenter = Layout.GridToWorldCenter(doorway.cell.x, doorway.cell.y);
            Vector3 outward = new Vector3(doorway.outwardDirection.x, 0f, doorway.outwardDirection.y);
            if (outward.sqrMagnitude < 0.01f) outward = Vector3.back;
            outward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, outward).normalized;
            Quaternion facing = Quaternion.LookRotation(faceIntoRoom ? -outward : outward, Vector3.up);

            float margin = 0.85f;
            float minX = room.x * ts + margin;
            float maxX = (room.x + room.width) * ts - margin;
            float minZ = room.y * ts + margin;
            float maxZ = (room.y + room.height) * ts - margin;

            Vector3 basePos = doorCenter - outward * (ts * 0.72f);
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 pos = basePos + right * (side * 2.65f);
                pos.x = Mathf.Clamp(pos.x, minX, maxX);
                pos.z = Mathf.Clamp(pos.z, minZ, maxZ);
                SpawnDecoration(theme.brazierPrefab, parent, pos, facing, 1f,
                    bottomY: 0f, floorOccupancy: true);
            }
        }

        bool PlaceCrystal(Transform parent, Vector2Int cell, GameObject prefab, float scale, System.Random rng)
        {
            if (prefab == null || !CorridorAnchor(cell, rng, out var point, out var inward)) return false;
            return SpawnDecoration(prefab, parent, point, Quaternion.LookRotation(inward), scale,
                bottomY: 0f, floorOccupancy: true, rejectFloorOverlap: true, rejectDecorationOverlap: true,
                backWallPoint: point, wallInward: inward) != null;
        }

        void BuildDungeonDressing()
        {
            if (theme == null) return;
            var wallDecor = theme.corridorWallDecorPrefabs;
            var floorDecor = theme.corridorFloorDecorPrefabs;
            var floorCandles = theme.floorCandlePrefabs != null
                ? theme.floorCandlePrefabs.Where(prefab => prefab != null).ToArray()
                : new GameObject[0];
            if (floorCandles.Length == 0 && theme.floorCandlePrefab != null)
                floorCandles = new[] { theme.floorCandlePrefab };
            if ((wallDecor == null || wallDecor.Length == 0) && (floorDecor == null || floorDecor.Length == 0)
                && theme.cupboards.Length == 0 && floorCandles.Length == 0)
                return;

            foreach (var room in Layout.Rooms)
            {
                foreach (var cell in room.enemySpawnCells)
                    floorDecorationBounds.Add(new Bounds(Layout.GridToWorldCenter(cell.x, cell.y), new Vector3(1.4f, 2f, 1.4f)));
                foreach (var cell in room.patrolCells)
                    floorDecorationBounds.Add(new Bounds(Layout.GridToWorldCenter(cell.x, cell.y), new Vector3(1.4f, 2f, 1.4f)));
            }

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

            if (theme.wallPrefab != null)
            {
                FurnishRooms(dressingRoot, rng);
                HangLanterns();
            }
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
#if UNITY_EDITOR
                // Editor-only API; a light spawned at runtime in a player has no baked data and renders realtime anyway.
                light.lightmapBakeType = LightmapBakeType.Realtime;
#endif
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
                    || room.patrolCells.Contains(cell)
                    || room.playerSpawnCell == cell
                    || room.altarCell == cell
                    || NearDoorway(room, cell))
                    return false;
            }
            return true;
        }

        bool CorridorAnchor(Vector2Int cell, System.Random rng, out Vector3 point, out Vector3 inward)
        {
            int start = rng.Next(4);
            for (int i = 0; i < 4; i++)
            {
                var dir = Inward[(start + i) % 4];
                if (!IsWall(cell.x - dir.x, cell.y - dir.y)) continue;
                inward = new Vector3(dir.x, 0f, dir.y);
                point = Layout.GridToWorldCenter(cell.x, cell.y) - inward * (settings.tileSize / 2 - WallFace);
                return true;
            }
            point = inward = default;
            return false;
        }

        bool PlaceCorridorWallDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            if (NearTrap(cell, 1) || !CorridorAnchor(cell, rng, out var point, out var inward)) return false;
            var prefab = prefabs[rng.Next(prefabs.Length)];
            if (prefab == null) return false;
            var rotation = Quaternion.LookRotation(inward);
            if (prefab.name.StartsWith("BannerHanging")) rotation *= Quaternion.Euler(90f, 0f, 0f);
            return SpawnDecoration(prefab, parent, point, rotation, RandomRange(rng, 0.8f, 1f),
                bottomY: rng.NextDouble() < 0.3 ? 8.2f : 3f, backWallPoint: point,
                wallInward: inward, rejectDecorationOverlap: true) != null;
        }

        bool PlaceCorridorFloorDecor(Transform parent, Vector2Int cell, GameObject[] prefabs, System.Random rng)
        {
            if (!CorridorAnchor(cell, rng, out var point, out var inward)) return false;
            var prefab = prefabs[rng.Next(prefabs.Length)];
            if (prefab == null) return false;
            var facing = prefab.name.StartsWith("Treasure_Chest") ? -inward : inward;
            return SpawnDecoration(prefab, parent, point, Quaternion.LookRotation(facing), RandomRange(rng, 0.72f, 0.82f),
                bottomY: 0f, floorOccupancy: true, rejectFloorOverlap: true, rejectDecorationOverlap: true,
                backWallPoint: point, wallInward: inward, movable: true) != null;
        }

        void HangLanterns()
        {
            if (theme.lantern == null || theme.ceilingLink == null || theme.floorTiles == null || theme.floorTiles.Length == 0) return;
            var ceiling = new GameObject("CeilingLanterns").transform;
            ceiling.SetParent(levelRoot, false);
            foreach (var room in Layout.Rooms)
            {
                // Keep the ceiling over the centre clear for the dragon and camera.
                for (int side = 0; side < 4; side++)
                {
                    float ts = settings.tileSize;
                    var position = new Vector3((room.x + ((side & 1) == 0 ? 1 : room.width - 1)) * ts,
                        WallTierHeight * WallTierCount - 0.11f,
                        (room.y + (side < 2 ? 1 : room.height - 1)) * ts);
                    int links = (side + room.levelIndex) % 2 == 0 ? 6 : 8;
                    var pendant = new GameObject($"Pendant_{room.levelIndex}_{side}").transform;
                    pendant.SetParent(ceiling, false);
                    pendant.position = position;
                    for (int i = 0; i <= links; i++)
                    {
                        bool last = i == links;
                        var part = Instantiate(last ? theme.lantern : theme.ceilingLink, position,
                            Quaternion.Euler(0f, i % 2 * 90f, 0f), pendant);
                        part.transform.localScale = Vector3.one * (last ? 1.65f : 0.63f);
                        StripNonStaticColliders(part);
                        var bounds = GetWorldRendererBounds(part.transform);
                        if (!bounds.HasValue) break;
                        part.transform.position += Vector3.up * (position.y - bounds.Value.max.y);
                        // Successive vertical chain links interlock by one wire diameter.
                        position.y -= bounds.Value.size.y - (i + 1 == links ? 0.045f : 0.13f);
                        if (last)
                        {
                            var light = part.GetComponentInChildren<Light>();
                            if (light == null) continue;
                            light.color = room.levelIndex == 6 ? new Color(1f, 0.28f, 0.08f) : new Color(1f, 0.69f, 0.38f);
                            light.range = 5f;
                            light.intensity = 1.2f;
                            light.shadows = LightShadows.None;
                        }
                    }
                }
            }
        }

        enum Bay { Library, Study, Alchemy, Pantry, Cellar, Treasury, Archive, Shrine }

        // Repeating wall sections for the safe room, stacks, distillery, stores, archive,
        // royal vault and the dragon's hoard. Door and column positions break the rhythm.
        static readonly Bay[][] RoomStyles =
        {
            new[] { Bay.Study, Bay.Library, Bay.Pantry, Bay.Archive },
            new[] { Bay.Library, Bay.Archive, Bay.Study, Bay.Library, Bay.Cellar },
            new[] { Bay.Alchemy, Bay.Pantry, Bay.Study, Bay.Alchemy, Bay.Archive },
            new[] { Bay.Cellar, Bay.Pantry, Bay.Treasury, Bay.Cellar, Bay.Alchemy },
            new[] { Bay.Archive, Bay.Study, Bay.Library, Bay.Archive, Bay.Alchemy },
            new[] { Bay.Treasury, Bay.Shrine, Bay.Library, Bay.Treasury, Bay.Study },
            new[] { Bay.Shrine, Bay.Treasury, Bay.Cellar, Bay.Shrine }
        };

        void FurnishRooms(Transform parent, System.Random rng)
        {
            GameObject Pick(GameObject[] set) => set != null && set.Length > 0 ? set[rng.Next(set.Length)] : null;
            foreach (var room in Layout.Rooms)
            {
                var style = RoomStyles[room.levelIndex];
                int section = rng.Next(style.Length);
                for (int side = 0; side < 4; side++)
                {
                    int length = side < 2 ? room.width : room.height;
                    int start = side < 2 ? room.x : room.y;
                    for (int i = 0; i < length; i++)
                    {
                        // Keep the outer lane open, especially at the four turns.
                        if (room.levelIndex == 6 && i % 2 == 0) continue;
                        float along = (start + i + 0.5f) * settings.tileSize;
                        if (!WallAnchor(room, side, along, out var point, out var inward)) continue;
                        var across = Vector3.Cross(Vector3.up, inward);
                        var rotation = Quaternion.LookRotation(inward);
                        // Multistory desks, cabinets, shelves and chairs face local +X. Chest latches face -Z.
                        var furniture = rotation * Quaternion.Euler(0f, -90f, 0f);
                        var chest = rotation * Quaternion.Euler(0f, 180f, 0f);

                        GameObject Place(GameObject prefab, float offset, Quaternion facing,
                            float height = 0f, bool loose = false, float scale = 1f)
                        {
                            var anchor = point + across * offset;
                            return SpawnDecoration(prefab, parent, anchor, facing, scale,
                                bottomY: height, floorOccupancy: height == 0f, rejectDecorationOverlap: true,
                                rejectFloorOverlap: height == 0f, backWallPoint: anchor, wallInward: inward,
                                movable: loose);
                        }

                        if (i == 0 || i == length - 1)
                        {
                            // Only one side owns each corner. Leave a walkway around the masonry.
                            if (side < 2)
                                Place(Pick(theme.jugs), 0f, rotation, loose: true, scale: 0.85f);
                            continue;
                        }

                        if (!HasDoorwayOnWall(room, side) && i * 2 + 1 == length) continue;
                        var bay = style[section++ % style.Length];
                        switch (bay)
                        {
                            case Bay.Library:
                                Place(Pick(theme.libraryCases), 0f, furniture);
                                break;
                            case Bay.Study:
                                var desk = Place(theme.alchemyTablePrefab, -0.54f, furniture);
                                if (desk != null) PlaceTabletopProps(desk.transform, theme.tabletopDecorPrefabs, rng);
                                Place(theme.chair, 0.85f, furniture, loose: true);
                                Place(Pick(theme.shelves), -0.54f, furniture, 1.68f);
                                break;
                            case Bay.Alchemy:
                                Place(Pick(theme.workbenches), 0.59f, furniture);
                                Place(Pick(theme.shelves), 0.59f, furniture, 1.82f);
                                Place(Pick(theme.jugs), -1.02f, rotation, loose: true, scale: 0.86f);
                                break;
                            case Bay.Pantry:
                                Place(Pick(theme.drawers), -0.9f, furniture);
                                Place(Pick(theme.shelves), -0.9f, furniture, 1.92f);
                                Place(Pick(theme.jugs), 0.76f, rotation, loose: true);
                                break;
                            case Bay.Archive:
                                Place(Pick(theme.cupboards), -0.62f, furniture);
                                Place(theme.ladder, 1.04f, rotation, scale: 1.9f);
                                break;
                            case Bay.Cellar:
                                Place(Pick(theme.barrels), 0f, rotation, scale: 0.87f);
                                Place(Pick(theme.shelves), 0f, furniture, 1.6f);
                                break;
                            case Bay.Treasury:
                                Place(Pick(theme.chests), -0.91f, chest, loose: true, scale: 1.18f);
                                Place(Pick(theme.chests), 0.48f, chest, loose: true);
                                Place(theme.floorLight, 1.48f, rotation);
                                break;
                            case Bay.Shrine:
                                Place(theme.floorLight, -1.1f, rotation);
                                Place(Pick(theme.jugs), 0f, rotation, scale: 0.88f);
                                Place(theme.floorLight, 1.1f, rotation);
                                break;
                        }
                    }
                }
            }
        }

        void PlaceTabletopProps(Transform table, GameObject[] prefabs, System.Random rng)
        {
            if (prefabs == null || prefabs.Length == 0 || !TryGetLocalRendererBounds(table, out var bounds)) return;
            // Three separate spaces along the long axis of Table_01. Each item follows the desk.
            for (int i = -1; i <= 1; i++)
            {
                var prefab = prefabs[rng.Next(prefabs.Length)];
                if (prefab == null) continue;
                var spot = table.TransformPoint(new Vector3(i == 0 ? 0.13f : -0.08f, bounds.max.y, i * 0.51f));
                var prop = Instantiate(prefab, spot, table.rotation, table);
                StripNonStaticColliders(prop);
                if (!TryGetLocalRendererBounds(prop.transform, out var item)) continue;
                float scale = Mathf.Min(1f, 0.45f / item.size.z, 0.75f / item.size.x);
                prop.transform.localScale = Vector3.one * scale;
                prop.transform.position += spot - prop.transform.TransformPoint(
                    new Vector3(item.center.x, item.min.y, item.center.z));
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
            decoration.SetActive(false);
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
            var bounds = GetWorldRendererBounds(root);
            if (!bounds.HasValue) return;
            // Project the actual world bounds, independent of the prefab's pivot and local front axis.
            var b = bounds.Value;
            float depth = Mathf.Abs(Vector3.Dot(b.extents, inward));
            var target = wallPoint + inward * depth;
            target.y = b.center.y;
            root.position += target - b.center;
        }

        void ConfigurePhysicalDecoration(GameObject decoration)
        {
            StripNonStaticColliders(decoration);
            if (!TryGetLocalRendererBounds(decoration.transform, out var bounds))
                return;

            var box = decoration.GetComponent<BoxCollider>();
            if (box == null) box = decoration.AddComponent<BoxCollider>();
            box.isTrigger = false;
            box.enabled = true;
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
