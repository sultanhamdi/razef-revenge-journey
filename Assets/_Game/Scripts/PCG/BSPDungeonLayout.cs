using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Razef.PCG
{
    [Serializable]
    public class BSPDungeonSettings
    {
        public int mapWidth = 48;
        public int mapHeight = 48;
        public float tileSize = 4f;
        public int minLeafSize = 9;
        public int maxLeafSize = 13;
        public int minRoomSize = 5;
        public int maxRoomSize = 7;
        public int roomMargin = 2;
        [Range(0f, 1f)] public float deadEndChance = 1f;
        public int minDeadEndLength = 2;
        public int maxDeadEndLength = 4;
        public int maxGenerationAttempts = 30;
        public int requiredRooms = 7;
    }

    /// <summary>
    /// Pure C# Binary Space Partitioning (BSP) + Constraint-Based dungeon generator.
    /// Generates 7 sequentially connected rooms (Safe Room, Levels 1–5, Boss Arena),
    /// L-shaped corridors with short explorative dead-end branches, procedural obstacles,
    /// CoverPoints, and BFS connectivity validation.
    /// </summary>
    public class BSPDungeonLayout
    {
        public const int BossRoomSize = 9;
        const float PillarSpacing = 0.95f;
        static readonly Vector2Int[] PillarPatterns =
        {
            new Vector2Int(1, 1),
            new Vector2Int(2, 1),
            new Vector2Int(3, 1),
            new Vector2Int(1, 2),
            new Vector2Int(1, 3),
            new Vector2Int(2, 2),
            new Vector2Int(3, 2),
            new Vector2Int(2, 3),
        };

        public BSPDungeonSettings Settings { get; }
        public int Seed { get; private set; }
        public TileType[,] Grid { get; private set; }
        public BSPNode RootNode { get; private set; }
        public List<BSPNode> LeafNodes { get; } = new List<BSPNode>();
        public List<DungeonRoom> Rooms { get; } = new List<DungeonRoom>();
        public List<Vector2Int> DeadEndTips { get; } = new List<Vector2Int>();
        public List<DungeonTrapPlacement> TrapPlacements { get; } = new List<DungeonTrapPlacement>();
        public IReadOnlyList<List<Vector2Int>> CorridorPaths => mainCorridorPaths;
        public Vector2Int StartPosition { get; private set; }
        public Vector2Int GoalPosition { get; private set; }

        System.Random rng;

        public BSPDungeonLayout(BSPDungeonSettings settings = null)
        {
            Settings = settings ?? new BSPDungeonSettings();
        }

        public bool Generate(int seed)
        {
            for (int attempt = 0; attempt < Settings.maxGenerationAttempts; attempt++)
            {
                int attemptSeed = unchecked(seed + attempt * 7919);
                if (TryGenerateOnce(attemptSeed))
                {
                    Seed = seed;
                    return true;
                }
            }
            return false;
        }

        bool TryGenerateOnce(int attemptSeed)
        {
            rng = new System.Random(attemptSeed);
            InitializeGrid();
            CreateBSP();

            var candidates = CreateCandidateRooms();
            if (candidates.Count < Settings.requiredRooms)
                return false;

            if (!SelectAndOrderRooms(candidates))
                return false;

            // Carve only the 7 ordered rooms into the grid.
            foreach (var room in Rooms)
                CarveRoom(room);

            if (!CreateCorridors())
                return false;

            CreateCorridorDeadEnds();
            PlaceStartAndGoal();
            PopulateRoomsAndObstacles();
            PopulateCorridorTraps(attemptSeed);

            return ValidateDungeon();
        }

        void InitializeGrid()
        {
            Grid = new TileType[Settings.mapWidth, Settings.mapHeight];
            for (int x = 0; x < Settings.mapWidth; x++)
            {
                for (int y = 0; y < Settings.mapHeight; y++)
                    Grid[x, y] = TileType.Wall;
            }
        }

        void CreateBSP()
        {
            RootNode = new BSPNode(1, 1, Settings.mapWidth - 2, Settings.mapHeight - 2);
            LeafNodes.Clear();
            SplitNode(RootNode);
        }

        void SplitNode(BSPNode node)
        {
            if (node.width <= Settings.maxLeafSize && node.height <= Settings.maxLeafSize)
            {
                LeafNodes.Add(node);
                return;
            }

            bool splitHorizontal;
            if (node.width > node.height * 1.25f)
                splitHorizontal = false;
            else if (node.height > node.width * 1.25f)
                splitHorizontal = true;
            else
                splitHorizontal = rng.NextDouble() > 0.5;

            if (splitHorizontal)
                SplitHorizontal(node);
            else
                SplitVertical(node);
        }

        void SplitHorizontal(BSPNode node)
        {
            if (node.height < Settings.minLeafSize * 2)
            {
                LeafNodes.Add(node);
                return;
            }

            int split = rng.Next(Settings.minLeafSize, node.height - Settings.minLeafSize + 1);
            node.left = new BSPNode(node.x, node.y, node.width, split);
            node.right = new BSPNode(node.x, node.y + split, node.width, node.height - split);

            SplitNode(node.left);
            SplitNode(node.right);
        }

        void SplitVertical(BSPNode node)
        {
            if (node.width < Settings.minLeafSize * 2)
            {
                LeafNodes.Add(node);
                return;
            }

            int split = rng.Next(Settings.minLeafSize, node.width - Settings.minLeafSize + 1);
            node.left = new BSPNode(node.x, node.y, split, node.height);
            node.right = new BSPNode(node.x + split, node.y, node.width - split, node.height);

            SplitNode(node.left);
            SplitNode(node.right);
        }

        List<DungeonRoom> CreateCandidateRooms()
        {
            var candidates = new List<DungeonRoom>();
            foreach (var leaf in LeafNodes)
            {
                int maxWidth = Mathf.Min(Settings.maxRoomSize, leaf.width - Settings.roomMargin * 2);
                int maxHeight = Mathf.Min(Settings.maxRoomSize, leaf.height - Settings.roomMargin * 2);
                if (maxWidth < Settings.minRoomSize || maxHeight < Settings.minRoomSize)
                    continue;

                int roomWidth = rng.Next(Settings.minRoomSize, maxWidth + 1);
                int roomHeight = rng.Next(Settings.minRoomSize, maxHeight + 1);

                int maxXOffset = leaf.width - roomWidth - Settings.roomMargin;
                int maxYOffset = leaf.height - roomHeight - Settings.roomMargin;

                int roomX = leaf.x + rng.Next(Settings.roomMargin, maxXOffset + 1);
                int roomY = leaf.y + rng.Next(Settings.roomMargin, maxYOffset + 1);

                var room = new DungeonRoom(roomX, roomY, roomWidth, roomHeight);
                leaf.room = room;
                candidates.Add(room);
            }
            return candidates;
        }

        bool SelectAndOrderRooms(List<DungeonRoom> candidates)
        {
            Rooms.Clear();
            var remaining = new List<DungeonRoom>(candidates);

            // Room 0 (Safe Room): closest to bottom-left corner.
            var start = remaining.OrderBy(r => r.Center.x + r.Center.y).First();
            start.levelIndex = 0;
            Rooms.Add(start);
            remaining.Remove(start);

            // Rooms 1..5: greedy nearest neighbor that has a clean L-corridor without hitting other selected rooms.
            for (int i = 1; i < Settings.requiredRooms - 1; i++)
            {
                var prev = Rooms[i - 1];
                var next = remaining
                    .OrderBy(r => Vector2Int.Distance(prev.Center, r.Center))
                    .FirstOrDefault(r => CanConnectCleanly(prev, r, Rooms));

                if (next == null) return false;
                next.levelIndex = i;
                Rooms.Add(next);
                remaining.Remove(next);
            }

            // Room 6 (Boss Arena): prefer a spacious room far from Start that connects cleanly from Room 5.
            var lastPrev = Rooms[Rooms.Count - 1];
            foreach (var candidate in remaining.OrderByDescending(r =>
                         Vector2Int.Distance(start.Center, r.Center) + r.Area * 0.5f))
            {
                // Test the actual enlarged footprint. Keep the map's outermost cells solid.
                var leaf = LeafNodes.First(node => node.room == candidate);
                int xMin = Mathf.Max(1, leaf.x);
                int yMin = Mathf.Max(1, leaf.y);
                int xMax = Mathf.Min(Settings.mapWidth - 1, leaf.x + leaf.width) - BossRoomSize;
                int yMax = Mathf.Min(Settings.mapHeight - 1, leaf.y + leaf.height) - BossRoomSize;
                if (xMax < xMin || yMax < yMin) continue;
                var boss = new DungeonRoom(
                    Mathf.Clamp(candidate.Center.x - BossRoomSize / 2, xMin, xMax),
                    Mathf.Clamp(candidate.Center.y - BossRoomSize / 2, yMin, yMax),
                    BossRoomSize, BossRoomSize);
                if (!CanConnectCleanly(lastPrev, boss, Rooms)) continue;
                leaf.room = boss;
                boss.levelIndex = Settings.requiredRooms - 1;
                Rooms.Add(boss);
                return true;
            }
            return false;
        }

        bool CanConnectCleanly(DungeonRoom a, DungeonRoom b, List<DungeonRoom> existing)
        {
            return TryBuildLCorridorCells(a.Center, b.Center, true, a, b, existing, out _)
                || TryBuildLCorridorCells(a.Center, b.Center, false, a, b, existing, out _);
        }

        void CarveRoom(DungeonRoom room)
        {
            for (int x = room.x; x < room.x + room.width; x++)
            {
                for (int y = room.y; y < room.y + room.height; y++)
                {
                    if (IsInsideGrid(x, y))
                        Grid[x, y] = TileType.Floor;
                }
            }
        }

        bool CreateCorridors()
        {
            DeadEndTips.Clear();
            var corridorPaths = new List<List<Vector2Int>>();

            for (int i = 0; i < Rooms.Count - 1; i++)
            {
                var fromRoom = Rooms[i];
                var toRoom = Rooms[i + 1];

                bool horizontalFirst = rng.NextDouble() > 0.5;
                List<Vector2Int> cells;

                // Prefer a winding 2-bend Z/S corridor; fall back to L-corridor if needed.
                if (!TryBuildWindingCorridorCells(fromRoom.Center, toRoom.Center, horizontalFirst, fromRoom, toRoom, Rooms, out cells) &&
                    !TryBuildWindingCorridorCells(fromRoom.Center, toRoom.Center, !horizontalFirst, fromRoom, toRoom, Rooms, out cells) &&
                    !TryBuildLCorridorCells(fromRoom.Center, toRoom.Center, horizontalFirst, fromRoom, toRoom, Rooms, out cells) &&
                    !TryBuildLCorridorCells(fromRoom.Center, toRoom.Center, !horizontalFirst, fromRoom, toRoom, Rooms, out cells) &&
                    !TryStraightCorridor(fromRoom, toRoom, out cells))
                {
                    return false;
                }

                // A valid path crosses each room boundary once at a right angle.
                int first = cells.FindIndex(c => !fromRoom.Contains(c));
                int last = cells.FindLastIndex(c => !toRoom.Contains(c));
                fromRoom.doorways.Add(new DoorwayCell
                {
                    cell = cells[first], outwardDirection = cells[first] - cells[first - 1]
                });
                toRoom.doorways.Add(new DoorwayCell
                {
                    cell = cells[last], outwardDirection = cells[last] - cells[last + 1], isEntrance = true
                });
                for (int c = first; c <= last; c++)
                    Grid[cells[c].x, cells[c].y] = c == first || c == last ? TileType.Doorway : TileType.Corridor;
                corridorPaths.Add(cells.GetRange(first + 1, last - first - 1));
            }

            // Store corridor paths for dead-end branching in a separate pass after all main corridors are carved.
            mainCorridorPaths = corridorPaths;
            return true;
        }

        List<List<Vector2Int>> mainCorridorPaths = new List<List<Vector2Int>>();

        void CreateCorridorDeadEnds()
        {
            foreach (var path in mainCorridorPaths)
            {
                if (path.Count < 4) continue;
                if (rng.NextDouble() > Settings.deadEndChance) continue;

                // Pick 1–3 interior corridor cells (at least 2 steps from doorways) for branching dead-ends.
                int branches = path.Count >= 12 ? 3 : (path.Count >= 7 ? 2 : 1);
                for (int b = 0; b < branches; b++)
                {
                    int idx = rng.Next(2, path.Count - 2);
                    Vector2Int origin = path[idx];
                    Vector2Int prev = path[idx - 1];
                    Vector2Int tangent = origin - prev;

                    // Perpendicular directions to the corridor segment.
                    Vector2Int perpA = new Vector2Int(-tangent.y, tangent.x);
                    Vector2Int perpB = -perpA;
                    Vector2Int dir = rng.NextDouble() > 0.5 ? perpA : perpB;

                    if (!TryCarveDeadEndBranch(origin, dir))
                        TryCarveDeadEndBranch(origin, -dir);
                }
            }
        }

        void PopulateCorridorTraps(int attemptSeed)
        {
            TrapPlacements.Clear();
            var trapRng = new System.Random(unchecked(attemptSeed ^ 0x5F3759DF));
            int kindOffset = trapRng.Next(System.Enum.GetValues(typeof(DungeonTrapKind)).Length);

            // Keep the first approach from the safe room clear; the next corridor starts the hazards.
            for (int pathIndex = 1; pathIndex < mainCorridorPaths.Count; pathIndex++)
            {
                var path = mainCorridorPaths[pathIndex];
                if (path.Count == 0) continue;

                int interval = trapRng.Next(4, 7);
                int firstIndex = path.Count > 4
                    ? trapRng.Next(1, Mathf.Min(4, path.Count))
                    : 0;
                bool placedOnPath = false;

                for (int i = firstIndex; i < path.Count; i += interval)
                {
                    AddTrap(path[i], DirectionAlong(path, i), kindOffset);
                    placedOnPath = true;
                }

                if (!placedOnPath)
                {
                    int index = path.Count / 2;
                    AddTrap(path[index], DirectionAlong(path, index), kindOffset);
                }
            }

            PopulateArenaTraps(trapRng, kindOffset);
        }

        void PopulateArenaTraps(System.Random trapRng, int kindOffset)
        {
            foreach (var arena in Rooms.Where(room => room.levelIndex > 0))
            {
                var candidates = new List<Vector2Int>();
                for (int x = arena.x + 1; x < arena.x + arena.width - 1; x++)
                {
                    for (int y = arena.y + 1; y < arena.y + arena.height - 1; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        if (Grid[x, y] != TileType.Floor || cell == arena.altarCell || cell == arena.playerSpawnCell)
                            continue;
                        // Keep traps on the two inner flanks, clear of the horns and lava.
                        if (arena.levelIndex == 6 && (Mathf.Abs(cell.y - arena.Center.y) != 2
                            || Mathf.Abs(cell.x - arena.Center.x) > 1))
                            continue;
                        if (arena.obstacles.Any(obstacle => obstacle.cell == cell)
                            || arena.enemySpawnCells.Any(spawn => spawn == cell)
                            || arena.doorways.Any(doorway => Mathf.Abs(doorway.cell.x - x) <= 1
                                && Mathf.Abs(doorway.cell.y - y) <= 1))
                            continue;
                        candidates.Add(cell);
                    }
                }

                for (int i = candidates.Count - 1; i > 0; i--)
                {
                    int swapIndex = trapRng.Next(i + 1);
                    (candidates[i], candidates[swapIndex]) = (candidates[swapIndex], candidates[i]);
                }

                int targetCount = Mathf.Min(arena.levelIndex == 6 ? 4 : 2, candidates.Count);
                int placed = 0;
                foreach (var cell in candidates)
                {
                    if (TrapPlacements.Any(trap => Mathf.Abs(trap.cell.x - cell.x) <= 1
                            && Mathf.Abs(trap.cell.y - cell.y) <= 1))
                        continue;

                    var forward = trapRng.Next(4) switch
                    {
                        0 => Vector2Int.up,
                        1 => Vector2Int.right,
                        2 => Vector2Int.down,
                        _ => Vector2Int.left
                    };
                    AddTrap(cell, forward, kindOffset);
                    placed++;
                    if (placed >= targetCount) break;
                }
            }
        }

        static bool IsInsideArena(Vector2Int cell, DungeonRoom room) =>
            cell.x > room.x && cell.x < room.x + room.width - 1
            && cell.y > room.y && cell.y < room.y + room.height - 1;

        static Vector2Int DirectionAlong(List<Vector2Int> path, int index)
        {
            if (index + 1 < path.Count)
                return path[index + 1] - path[index];
            if (index > 0)
                return path[index] - path[index - 1];
            return Vector2Int.up;
        }

        void AddTrap(Vector2Int cell, Vector2Int forward, int kindOffset)
        {
            if (TrapPlacements.Any(trap => trap.cell == cell)) return;
            TrapPlacements.Add(new DungeonTrapPlacement
            {
                cell = cell,
                forward = forward,
                kind = (DungeonTrapKind)((TrapPlacements.Count + kindOffset) % System.Enum.GetValues(typeof(DungeonTrapKind)).Length)
            });
        }

        bool TryCarveDeadEndBranch(Vector2Int origin, Vector2Int dir)
        {
            if (dir == Vector2Int.zero) return false;
            int targetLength = rng.Next(Settings.minDeadEndLength, Settings.maxDeadEndLength + 1);
            var carved = new List<Vector2Int>();
            Vector2Int cur = origin;
            Vector2Int currentDir = dir;

            for (int step = 1; step <= targetLength; step++)
            {
                // Optional 90-degree bend halfway through the dead-end branch for extra winding feel.
                if (step == 3 && targetLength >= 3 && rng.NextDouble() < 0.5)
                {
                    Vector2Int bendA = new Vector2Int(-currentDir.y, currentDir.x);
                    currentDir = rng.NextDouble() > 0.5 ? bendA : -bendA;
                }

                Vector2Int next = cur + currentDir;
                if (!IsInsideGrid(next.x, next.y) || next.x <= 1 || next.x >= Settings.mapWidth - 2 || next.y <= 1 || next.y >= Settings.mapHeight - 2)
                    break;

                if (Rooms.Any(r => r.Contains(next, 1)))
                    break;

                if (!HasOnlyBackNeighborWalkable(next, cur))
                    break;

                carved.Add(next);
                cur = next;
            }

            if (carved.Count < Settings.minDeadEndLength)
                return false;

            foreach (var c in carved)
                Grid[c.x, c.y] = TileType.Corridor;

            DeadEndTips.Add(carved[carved.Count - 1]);
            return true;
        }

        bool HasOnlyBackNeighborWalkable(Vector2Int cell, Vector2Int cameFrom)
        {
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    if (dx == 0 && dy == 0) continue;
                    int nx = cell.x + dx;
                    int ny = cell.y + dy;
                    if (!IsInsideGrid(nx, ny)) return false;

                    var neighbor = new Vector2Int(nx, ny);
                    if (neighbor == cameFrom) continue;

                    // Allow diagonal neighbors of cameFrom only if they are Wall (prevents 2-wide blobs).
                    if (Grid[nx, ny] != TileType.Wall)
                        return false;
                }
            }
            return true;
        }

        bool TryBuildWindingCorridorCells(
            Vector2Int from,
            Vector2Int to,
            bool horizontalFirst,
            DungeonRoom roomA,
            DungeonRoom roomB,
            List<DungeonRoom> allRooms,
            out List<Vector2Int> cells)
        {
            cells = new List<Vector2Int>();
            int dx = Mathf.Abs(to.x - from.x);
            int dy = Mathf.Abs(to.y - from.y);
            if (dx < 5 && dy < 5) return false;

            if (horizontalFirst && dx >= 5)
            {
                int midX = (from.x + to.x) / 2 + rng.Next(-1, 2);
                int jogY = Mathf.Clamp(to.y + rng.Next(-2, 3), 2, Settings.mapHeight - 3);
                var p1 = new Vector2Int(midX, from.y);
                var p2 = new Vector2Int(midX, jogY);
                var p3 = new Vector2Int(to.x, jogY);
                AppendLine(from, p1, cells);
                AppendLine(p1, p2, cells);
                AppendLine(p2, p3, cells);
                AppendLine(p3, to, cells);
            }
            else if (dy >= 5)
            {
                int midY = (from.y + to.y) / 2 + rng.Next(-1, 2);
                int jogX = Mathf.Clamp(to.x + rng.Next(-2, 3), 2, Settings.mapWidth - 3);
                var p1 = new Vector2Int(from.x, midY);
                var p2 = new Vector2Int(jogX, midY);
                var p3 = new Vector2Int(jogX, to.y);
                AppendLine(from, p1, cells);
                AppendLine(p1, p2, cells);
                AppendLine(p2, p3, cells);
                AppendLine(p3, to, cells);
            }
            else
            {
                return false;
            }

            return ValidateCorridorCells(cells, roomA, roomB, allRooms);
        }

        bool TryBuildLCorridorCells(
            Vector2Int from,
            Vector2Int to,
            bool horizontalFirst,
            DungeonRoom roomA,
            DungeonRoom roomB,
            List<DungeonRoom> allRooms,
            out List<Vector2Int> cells)
        {
            cells = new List<Vector2Int>();
            Vector2Int corner = horizontalFirst ? new Vector2Int(to.x, from.y) : new Vector2Int(from.x, to.y);

            AppendLine(from, corner, cells);
            AppendLine(corner, to, cells);

            return ValidateCorridorCells(cells, roomA, roomB, allRooms);
        }

        // Offset rooms can share a straight lane when both centre-to-centre bends hit a jamb.
        bool TryStraightCorridor(DungeonRoom a, DungeonRoom b, out List<Vector2Int> cells)
        {
            cells = new List<Vector2Int>();
            for (int x = Mathf.Max(a.x, b.x) + 1; x < Mathf.Min(a.x + a.width, b.x + b.width) - 1; x++)
            {
                cells.Clear();
                AppendLine(new Vector2Int(x, a.Center.y), new Vector2Int(x, b.Center.y), cells);
                if (ValidateCorridorCells(cells, a, b, Rooms)) return true;
            }
            for (int y = Mathf.Max(a.y, b.y) + 1; y < Mathf.Min(a.y + a.height, b.y + b.height) - 1; y++)
            {
                cells.Clear();
                AppendLine(new Vector2Int(a.Center.x, y), new Vector2Int(b.Center.x, y), cells);
                if (ValidateCorridorCells(cells, a, b, Rooms)) return true;
            }
            return false;
        }

        static readonly Vector2Int[] Neighbors = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };

        bool ValidateCorridorCells(List<Vector2Int> cells, DungeonRoom roomA, DungeonRoom roomB, List<DungeonRoom> allRooms)
        {
            foreach (var c in cells)
            {
                if (!IsInsideGrid(c.x, c.y)) return false;
                foreach (var other in allRooms)
                {
                    if (other == roomA || other == roomB) continue;
                    // Keep 1-cell wall margin from any unrelated room.
                    if (other.Contains(c, 1)) return false;
                }
            }
            // The room selection pass only checks unrelated rooms. Carving also checks the grid.
            if (Grid[roomA.Center.x, roomA.Center.y] == TileType.Wall) return true;
            int first = cells.FindIndex(c => !roomA.Contains(c));
            int last = cells.FindLastIndex(c => !roomB.Contains(c));
            if (first < 1 || last + 1 >= cells.Count || last - first < 2) return false;
            // Leave room for the dry causeway between the entrance and the inner platform.
            if (roomB.levelIndex == 6)
            {
                var offset = cells[last] - roomB.Center;
                if (Mathf.Min(Mathf.Abs(offset.x), Mathf.Abs(offset.y)) > 2) return false;
            }
            if (cells[first] - cells[first - 1] != cells[first + 1] - cells[first]
                || cells[last] - cells[last - 1] != cells[last + 1] - cells[last]) return false;

            for (int i = first; i <= last; i++)
            {
                var cell = cells[i];
                if (Grid[cell.x, cell.y] != TileType.Wall) return false;
                foreach (var dir in Neighbors)
                {
                    var next = cell + dir;
                    if (next == cells[i - 1] || next == cells[i + 1]) continue;
                    if (!IsInsideGrid(next.x, next.y) || Grid[next.x, next.y] != TileType.Wall) return false;
                }
            }
            return true;
        }

        static void AppendLine(Vector2Int start, Vector2Int end, List<Vector2Int> list)
        {
            Vector2Int cur = start;
            if (list.Count == 0 || list[list.Count - 1] != cur)
                list.Add(cur);

            while (cur != end)
            {
                if (cur.x != end.x) cur.x += Math.Sign(end.x - cur.x);
                else if (cur.y != end.y) cur.y += Math.Sign(end.y - cur.y);
                list.Add(cur);
            }
        }

        void PlaceStartAndGoal()
        {
            StartPosition = Rooms[0].Center;
            GoalPosition = Rooms[Rooms.Count - 1].Center;
            Grid[StartPosition.x, StartPosition.y] = TileType.Start;
            Grid[GoalPosition.x, GoalPosition.y] = TileType.Goal;
        }

        void PopulateRoomsAndObstacles()
        {
            foreach (var room in Rooms)
            {
                room.altarCell = room.Center;
                room.playerSpawnCell = FindPlayerSpawnCell(room);

                if (room.levelIndex == 0)
                {
                    room.patrolCells.AddRange(BuildPatrolCells(room));
                    continue; // Safe Room has no enemies or obstacles.
                }

                if (room.levelIndex == 6)
                {
                    PlaceBossObstacles(room);
                    PlaceEnemySpawns(room, 2);
                }
                else
                {
                    PlaceCombatRoomObstacles(room);
                    PlaceEnemySpawns(room, 6);
                }

                // Pick patrol cells AFTER obstacles so waypoints never land inside Not-Walkable pillars.
                room.patrolCells.AddRange(BuildPatrolCells(room));
                ComputeCoverPositions(room);
            }
        }

        Vector2Int FindPlayerSpawnCell(DungeonRoom room)
        {
            foreach (var d in room.doorways)
            {
                if (!d.isEntrance) continue;
                Vector2Int inside = d.cell - d.outwardDirection;
                if (room.Contains(inside) && inside != room.altarCell)
                    return inside;
            }
            return new Vector2Int(room.x + 1, room.y + 1);
        }

        IEnumerable<Vector2Int> BuildPatrolCells(DungeonRoom room)
        {
            Vector2Int[] idealCorners =
            {
                new Vector2Int(room.x + 1, room.y + 1),
                new Vector2Int(room.x + room.width - 2, room.y + 1),
                new Vector2Int(room.x + room.width - 2, room.y + room.height - 2),
                new Vector2Int(room.x + 1, room.y + room.height - 2),
            };

            var used = new HashSet<Vector2Int>();
            var chosen = new List<Vector2Int>(4);
            foreach (var target in idealCorners)
            {
                if (IsWalkable(target.x, target.y) && !used.Contains(target))
                {
                    used.Add(target);
                    chosen.Add(target);
                    continue;
                }

                // Target corner was occupied by a pillar obstacle: pick nearest walkable unused cell in the room.
                Vector2Int best = target;
                int bestDistSq = int.MaxValue;
                bool found = false;
                for (int x = room.x; x < room.x + room.width; x++)
                {
                    for (int y = room.y; y < room.y + room.height; y++)
                    {
                        var candidate = new Vector2Int(x, y);
                        if (!IsWalkable(x, y) || used.Contains(candidate)) continue;
                        int dx = x - target.x;
                        int dy = y - target.y;
                        int dSq = dx * dx + dy * dy;
                        if (dSq < bestDistSq)
                        {
                            bestDistSq = dSq;
                            best = candidate;
                            found = true;
                        }
                    }
                }
                if (found)
                {
                    used.Add(best);
                    chosen.Add(best);
                }
            }
            return chosen;
        }

        void PlaceBossObstacles(DungeonRoom room)
        {
            // Reserve three symmetric cells for the infernal columns around the centerpiece.
            Vector2Int c = room.Center;
            var candidates = new[]
            {
                new Vector2Int(c.x - 2, c.y + 2),
                new Vector2Int(c.x + 2, c.y + 2),
                new Vector2Int(c.x, c.y - 2),
            };
            foreach (var p in candidates)
            {
                if (!CanPlaceObstacle(room, p)) continue;
                Grid[p.x, p.y] = TileType.Obstacle;
                room.obstacles.Add(new ObstaclePlacement
                {
                    cell = p,
                    pillarColumns = 1,
                    pillarRows = 1,
                    kind = ObstacleKind.StonePillar,
                    size = new Vector2(1.8f, 1.8f)
                });
            }
        }

        void PlaceCombatRoomObstacles(DungeonRoom room)
        {
            int desired = room.levelIndex switch
            {
                1 => 4,
                2 => 5,
                3 => 8, // Tactical cover for Shooters
                4 => 7,
                5 => 9,
                _ => 5
            };

            var interior = new List<Vector2Int>();
            for (int x = room.x + 1; x <= room.x + room.width - 2; x++)
            {
                for (int y = room.y + 1; y <= room.y + room.height - 2; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (CanPlaceObstacle(room, p)) interior.Add(p);
                }
            }

            // Shuffle interior candidates deterministically.
            for (int i = interior.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (interior[i], interior[j]) = (interior[j], interior[i]);
            }

            int placed = 0;
            foreach (var p in interior)
            {
                if (placed >= desired) break;
                // Allow diagonal neighbors so rooms feel richly populated, while avoiding adjacent 4-neighbor walls blocking paths.
                if (room.obstacles.Any(o => Mathf.Abs(o.cell.x - p.x) + Mathf.Abs(o.cell.y - p.y) <= 1))
                    continue;

                var pattern = PillarPatterns[rng.Next(PillarPatterns.Length)];
                Grid[p.x, p.y] = TileType.Obstacle;
                room.obstacles.Add(new ObstaclePlacement
                {
                    cell = p,
                    size = new Vector2(pattern.x * PillarSpacing, pattern.y * PillarSpacing),
                    pillarColumns = pattern.x,
                    pillarRows = pattern.y,
                    kind = ObstacleKind.StonePillar
                });
                placed++;
            }
        }

        bool CanPlaceObstacle(DungeonRoom room, Vector2Int cell)
        {
            if (!room.Contains(cell)) return false;
            if (cell == room.altarCell || cell == room.playerSpawnCell) return false;
            // Keep clearance around the Altar (1-cell ring on large rooms, exact cell + cardinals on 6x6 rooms) and every doorway.
            int altarClear = (room.width >= 7 && room.height >= 7) ? 1 : 0;
            if (Mathf.Abs(cell.x - room.altarCell.x) <= altarClear && Mathf.Abs(cell.y - room.altarCell.y) <= altarClear)
                return false;
            foreach (var d in room.doorways)
            {
                if (Vector2Int.Distance(cell, d.cell) <= 1.5f)
                    return false;
            }
            return Grid[cell.x, cell.y] == TileType.Floor;
        }

        void PlaceEnemySpawns(DungeonRoom room, int desiredCount)
        {
            // Prefer cells away from the entrance doorway and not occupied by obstacles or Altar.
            Vector2Int? entrance = null;
            foreach (var d in room.doorways)
                if (d.isEntrance) entrance = d.cell;

            var walkable = new List<Vector2Int>();
            for (int x = room.x; x < room.x + room.width; x++)
            {
                for (int y = room.y; y < room.y + room.height; y++)
                {
                    var p = new Vector2Int(x, y);
                    if (Grid[x, y] != TileType.Floor) continue;
                    // The two open corners of the inner platform are reserved for the dragon.
                    if (room.levelIndex == 6 && (Mathf.Abs(x - room.Center.x) != 2 || y != room.Center.y - 2))
                        continue;
                    if (p == room.altarCell || p == room.playerSpawnCell) continue;
                    if (room.doorways.Any(d => Vector2Int.Distance(p, d.cell) <= 1.5f)) continue;
                    walkable.Add(p);
                }
            }

            if (entrance.HasValue)
                walkable = walkable.OrderByDescending(p => Vector2Int.Distance(p, entrance.Value)).ToList();

            foreach (var p in walkable)
            {
                if (room.enemySpawnCells.Count >= desiredCount) break;
                room.enemySpawnCells.Add(p);
            }

            if (room.enemySpawnCells.Count == 0)
                room.enemySpawnCells.Add(room.Center);
        }

        void ComputeCoverPositions(DungeonRoom room)
        {
            const float coverOffset = 1.2f;
            const float minSide = 1.2f;
            const float minSpacing = 0.8f;
            float ts = Settings.tileSize;

            float minX = (room.x + 0.35f) * ts;
            float maxX = (room.x + room.width - 0.35f) * ts;
            float minZ = (room.y + 0.35f) * ts;
            float maxZ = (room.y + room.height - 0.35f) * ts;

            foreach (var obs in room.obstacles)
            {
                Vector2 center = new Vector2((obs.cell.x + 0.5f) * ts, (obs.cell.y + 0.5f) * ts);
                var candidates = new List<Vector2>();
                if (obs.size.y >= minSide)
                {
                    candidates.Add(center + new Vector2(obs.size.x * 0.5f + coverOffset, 0f));
                    candidates.Add(center - new Vector2(obs.size.x * 0.5f + coverOffset, 0f));
                }
                if (obs.size.x >= minSide)
                {
                    candidates.Add(center + new Vector2(0f, obs.size.y * 0.5f + coverOffset));
                    candidates.Add(center - new Vector2(0f, obs.size.y * 0.5f + coverOffset));
                }

                foreach (var c in candidates)
                {
                    if (c.x < minX || c.x > maxX || c.y < minZ || c.y > maxZ) continue;
                    if (room.coverPositions.Any(q => Vector2.Distance(c, q) < minSpacing)) continue;
                    room.coverPositions.Add(c);
                }
            }
        }

        // Check the final grid after all other corridors and branches have been carved.
        bool HasSealedPerimeter(DungeonRoom room)
        {
            foreach (var door in room.doorways)
            {
                var c = door.cell;
                var d = door.outwardDirection;
                var side = new Vector2Int(-d.y, d.x);
                if (Grid[c.x, c.y] != TileType.Doorway || !room.Contains(c - d)
                    || !IsWalkable(c.x - d.x, c.y - d.y)
                    || Grid[c.x + d.x, c.y + d.y] != TileType.Corridor
                    || Grid[c.x + side.x, c.y + side.y] != TileType.Wall
                    || Grid[c.x - side.x, c.y - side.y] != TileType.Wall) return false;
            }
            for (int x = room.x; x < room.x + room.width; x++)
                for (int y = room.y; y < room.y + room.height; y++)
                    foreach (var dir in Neighbors)
                    {
                        var next = new Vector2Int(x, y) + dir;
                        if (room.Contains(next) || Grid[next.x, next.y] == TileType.Wall) continue;
                        if (!room.doorways.Any(d => d.cell == next && d.outwardDirection == dir)) return false;
                    }
            return true;
        }

        public bool ValidateDungeon()
        {
            if (Rooms.Count != Settings.requiredRooms) return false;
            if (!IsInsideGrid(StartPosition.x, StartPosition.y) || !IsInsideGrid(GoalPosition.x, GoalPosition.y)) return false;
            if (!HasPathToGoal()) return false;

            // Verify every room's center, spawns, and patrol points are reachable from StartPosition.
            var visited = RunBfs(StartPosition, blockedRoom: null);
            foreach (var room in Rooms)
            {
                if (!HasSealedPerimeter(room)) return false;
                if (!visited[room.Center.x, room.Center.y]) return false;
                if (!visited[room.altarCell.x, room.altarCell.y]) return false;
                foreach (var s in room.enemySpawnCells)
                    if (!visited[s.x, s.y]) return false;
                foreach (var p in room.patrolCells)
                    if (!IsWalkable(p.x, p.y) || !visited[p.x, p.y]) return false;
            }

            // Ensure sequential progression: blocking any intermediate room 1..5 must cut off GoalPosition.
            for (int i = 1; i < Rooms.Count - 1; i++)
            {
                var blockedVisited = RunBfs(StartPosition, blockedRoom: Rooms[i]);
                if (blockedVisited[GoalPosition.x, GoalPosition.y])
                    return false;
            }

            return true;
        }

        public bool HasPathToGoal()
        {
            var visited = RunBfs(StartPosition, blockedRoom: null);
            return visited[GoalPosition.x, GoalPosition.y];
        }

        bool[,] RunBfs(Vector2Int origin, DungeonRoom blockedRoom)
        {
            bool[,] visited = new bool[Settings.mapWidth, Settings.mapHeight];
            if (!IsWalkable(origin.x, origin.y)) return visited;

            var queue = new Queue<Vector2Int>();
            queue.Enqueue(origin);
            visited[origin.x, origin.y] = true;

            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (queue.Count > 0)
            {
                var cur = queue.Dequeue();
                foreach (var d in dirs)
                {
                    var next = cur + d;
                    if (!IsInsideGrid(next.x, next.y) || visited[next.x, next.y]) continue;
                    if (!IsWalkable(next.x, next.y)) continue;
                    if (blockedRoom != null && blockedRoom.Contains(next)) continue;

                    visited[next.x, next.y] = true;
                    queue.Enqueue(next);
                }
            }
            return visited;
        }

        public bool IsWalkable(int x, int y)
        {
            if (!IsInsideGrid(x, y)) return false;
            var t = Grid[x, y];
            return t != TileType.Wall && t != TileType.Obstacle;
        }

        public bool IsInsideGrid(int x, int y) =>
            x >= 0 && x < Settings.mapWidth && y >= 0 && y < Settings.mapHeight;

        public Vector3 GridToWorldCenter(int x, int y) =>
            new Vector3((x + 0.5f) * Settings.tileSize, 0f, (y + 0.5f) * Settings.tileSize);
    }
}
