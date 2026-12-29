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
        public GameObject floorCandlePrefab;
        public GameObject[] floorCandlePrefabs = new GameObject[0];
        public GameObject doorSlabPrefab;

        [Header("Procedural Obstacles")]
        public GameObject stonePillarPrefab;
        public GameObject pillarBrazierPrefab;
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

        [Header("Multistory Dungeons 2")]
        public GameObject[] cupboards = new GameObject[0];
        public GameObject[] libraryCases = new GameObject[0];
        public GameObject[] workbenches = new GameObject[0];
        public GameObject[] shelves = new GameObject[0];
        public GameObject[] drawers = new GameObject[0];
        public GameObject[] barrels = new GameObject[0];
        public GameObject[] jugs = new GameObject[0];
        public GameObject[] chests = new GameObject[0];
        public GameObject chair;
        public GameObject ladder;
        public GameObject floorLight;
        public GameObject ceilingLink;
        public GameObject lantern;
        public GameObject[] tabletopDecorPrefabs = new GameObject[0];

        [Header("Infernal Boss Arena")]
        public GameObject infernoTowerPrefab;
        public GameObject infernoWellPrefab;
        public GameObject infernoStairsPrefab;
        public GameObject[] infernoCliffPrefabs = new GameObject[0];
        public GameObject infernoColumnPrefab;
        public GameObject infernoHornPrefab;
        public Material lavaMaterial;
        public Mesh steppingStoneMesh;
        public Material steppingStoneMaterial;
        public GameObject[] infernoGrassPrefabs = new GameObject[0];

        [Header("Procedural Traps")]
        public GameObject spikeTrapPrefab;
        public GameObject swingTrapPrefab;
        public GameObject spearTrapPrefab;
        public GameObject bladeTrapPrefab;
        public GameObject floorTrapDoorPrefab;

        [Header("Handmade Props (Razef/Build/Handmade Props)")]
        public GameObject armillaryPrefab;
        public GameObject brazierPrefab;
        public GameObject largeCrystalPrefab;
        public GameObject[] smallCrystalPrefabs = new GameObject[0];
    }
}

