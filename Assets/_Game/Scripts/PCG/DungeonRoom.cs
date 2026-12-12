using System;
using System.Collections.Generic;
using UnityEngine;

namespace Razef.PCG
{
    [Serializable]
    public struct DoorwayCell
    {
        public Vector2Int cell;
        /// <summary>Outward direction from the room interior into the corridor.</summary>
        public Vector2Int outwardDirection;
        public bool isEntrance;
    }

    [Serializable]
    public struct ObstaclePlacement
    {
        public Vector2Int cell;
        public Vector2 size;
        public int pillarColumns;
        public int pillarRows;
        public ObstacleKind kind;
    }

    /// <summary>A rectangular room carved inside a BSP leaf, storing its grid bounds, doorways, obstacles, and gameplay anchors.</summary>
    [Serializable]
    public class DungeonRoom
    {
        public int x;
        public int y;
        public int width;
        public int height;
        public int levelIndex;

        public Vector2Int playerSpawnCell;
        public Vector2Int altarCell;
        public List<DoorwayCell> doorways = new List<DoorwayCell>();
        public List<ObstaclePlacement> obstacles = new List<ObstaclePlacement>();
        public List<Vector2Int> enemySpawnCells = new List<Vector2Int>();
        public List<Vector2Int> patrolCells = new List<Vector2Int>();
        public List<Vector2> coverPositions = new List<Vector2>();

        public DungeonRoom(int x, int y, int width, int height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }

        public Vector2Int Center => new Vector2Int(x + width / 2, y + height / 2);

        public int Area => width * height;

        public bool Contains(int gx, int gy, int padding = 0) =>
            gx >= x - padding && gx < x + width + padding &&
            gy >= y - padding && gy < y + height + padding;

        public bool Contains(Vector2Int p, int padding = 0) => Contains(p.x, p.y, padding);
    }
}

