namespace Razef.PCG
{
    /// <summary>Grid cell categories for the BSP procedural dungeon (Modul 10).</summary>
    public enum TileType
    {
        Wall,
        Floor,
        Corridor,
        Doorway,
        Start,
        Goal,
        Obstacle
    }

    /// <summary>Visual/gameplay obstacle types placed procedurally inside combat rooms.</summary>
    public enum ObstacleKind
    {
        StonePillar,
        PartitionWall,
        AlchemyTable,
        Bookshelf,
        BarrelCluster
    }
}

