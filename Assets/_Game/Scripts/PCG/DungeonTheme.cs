using UnityEngine;

namespace Razef.PCG
{
    /// <summary>Modular 3D asset references used by <see cref="DungeonGenerator"/> at runtime (no Editor/AssetDatabase dependency).</summary>
    [CreateAssetMenu(menuName = "Razef/Dungeon Theme", fileName = "DungeonTheme")]
    public class DungeonTheme : ScriptableObject
    {
        [Header("Structure (DungeonModularPack)")]
        public GameObject[] floorTiles = new GameObject[0];
        public GameObject wallPrefab;
        public GameObject archPrefab;
        public GameObject cornerPillarPrefab;
        public GameObject torchPrefab;
        public GameObject doorSlabPrefab;

        [Header("Procedural Obstacles")]
        public GameObject stonePillarPrefab;
        public GameObject partitionWallPrefab;
        public GameObject alchemyTablePrefab;
        public GameObject bookshelfPrefab;
        public GameObject barrelClusterPrefab;

        [Header("Gameplay & Decor")]
        public GameObject altarPrefab;
        public GameObject deadEndDecorPrefab;
        public GameObject trapVfxPrefab;
        public GameObject[] corridorWallDecorPrefabs = new GameObject[0];
        public GameObject[] corridorFloorDecorPrefabs = new GameObject[0];
        public GameObject[] roomEdgeDecorPrefabs = new GameObject[0];

        [Header("Procedural Traps")]
        public GameObject spikeTrapPrefab;
        public GameObject swingTrapPrefab;
        public GameObject spearTrapPrefab;
        public GameObject bladeTrapPrefab;
        public GameObject floorTrapDoorPrefab;
    }
}

