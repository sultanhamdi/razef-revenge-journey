using UnityEngine;

namespace Razef.AI
{
    /// <summary>LastKnownPosition memory (design doc §7.2): drives Search until it expires.</summary>
    public sealed class EnemyMemory
    {
        public Vector3 LastKnownPosition { get; private set; }
        public bool HasPosition { get; private set; }
        public float LastSeenTime { get; private set; }

        public void Record(Vector3 position, float time)
        {
            LastKnownPosition = position;
            LastSeenTime = time;
            HasPosition = true;
        }

        public bool HasMemory(float now, float duration) => HasPosition && now - LastSeenTime <= duration;

        public void Forget() => HasPosition = false;
    }
}
