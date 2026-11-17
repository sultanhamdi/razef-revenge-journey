using System;
using Unity.AI.Navigation;
using UnityEngine;

namespace Razef.Levels
{
    /// <summary>Root of a level prefab or procedural room: the anchors LevelManager and the AI need (design doc §6).</summary>
    public class LevelRoot : MonoBehaviour
    {
        public int levelIndex;
        public Transform playerSpawn;
        public Transform[] enemySpawns = new Transform[0];
        public Transform altarPoint;
        public Door entranceDoor;
        public Door exitDoor;
        public Door[] doors = new Door[0];
        public Altar altar;
        public Transform[] patrolPoints = new Transform[0];
        public NavMeshSurface navSurface;
        [Tooltip("Multiplies the camera's follow distance in this level (the dragon's lair is wider and its boss taller).")]
        public float cameraZoom = 1f;
        [Tooltip("World-space interior bounds of this room for detecting player entry in a connected dungeon.")]
        public Bounds roomBounds;

        public CoverPoint[] CoverPoints { get; private set; } = new CoverPoint[0];
        public event Action<LevelRoot> PlayerEntered;

        Transform trackedPlayer;
        bool entryTriggered;

        void Awake() => CollectCoverPoints();

        void OnValidate() => CollectCoverPoints();

        public void RefreshCoverPoints() => CollectCoverPoints();

        void CollectCoverPoints() => CoverPoints = GetComponentsInChildren<CoverPoint>(true);

        public void BuildNavMesh()
        {
            if (navSurface != null) navSurface.BuildNavMesh();
        }

        public void TrackPlayerEntry(Transform player)
        {
            trackedPlayer = player;
            entryTriggered = false;
        }

        public void StopTrackingPlayerEntry() => trackedPlayer = null;

        public void SetDoorsOpen(bool open)
        {
            SetDoorState(entranceDoor, open);
            SetDoorState(exitDoor, open);
            if (doors == null) return;
            foreach (var d in doors) SetDoorState(d, open);
        }

        static void SetDoorState(Door door, bool open)
        {
            if (door == null) return;
            if (open) door.Open();
            else door.Close();
        }

        void Update()
        {
            if (entryTriggered || trackedPlayer == null || roomBounds.size.sqrMagnitude <= 0.01f) return;
            Vector3 p = trackedPlayer.position;
            p.y = roomBounds.center.y;
            if (roomBounds.Contains(p))
            {
                entryTriggered = true;
                PlayerEntered?.Invoke(this);
            }
        }
    }
}
