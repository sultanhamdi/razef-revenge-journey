using Unity.AI.Navigation;
using UnityEngine;

namespace Razef.Levels
{
    /// <summary>Root of a level prefab: the anchors LevelManager and the AI need (design doc §6).</summary>
    public class LevelRoot : MonoBehaviour
    {
        public Transform playerSpawn;
        public Transform[] enemySpawns = new Transform[0];
        public Transform altarPoint;
        public Door exitDoor;
        public Altar altar;
        public Transform[] patrolPoints = new Transform[0];
        public NavMeshSurface navSurface;
        [Tooltip("Multiplies the camera's follow distance in this level (the dragon's lair is wider and its boss taller).")]
        public float cameraZoom = 1f;

        public CoverPoint[] CoverPoints { get; private set; } = new CoverPoint[0];

        void Awake() => CollectCoverPoints();

        void OnValidate() => CollectCoverPoints();

        void CollectCoverPoints() => CoverPoints = GetComponentsInChildren<CoverPoint>(true);

        public void BuildNavMesh()
        {
            if (navSurface != null) navSurface.BuildNavMesh();
        }
    }
}
