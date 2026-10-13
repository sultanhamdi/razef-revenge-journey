using Razef.Core;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Cone FOV + Physics.Raycast line of sight (design doc §7.2).</summary>
    public class EnemyPerception : MonoBehaviour
    {
        const float ForcedAwareDuration = 1f;

        public Transform eye;

        float forcedAwareUntil = float.NegativeInfinity;

        public float FovDeg { get; private set; } = 90f;
        public float ViewDistance { get; private set; } = 12f;
        public bool CanSeePlayer { get; private set; }
        /// <summary>Where the last line-of-sight ray ended (player chest or the blocking obstacle) — for debug drawing.</summary>
        public Vector3 LastRayEnd { get; private set; }
        public Vector3 EyePosition => eye != null ? eye.position : transform.position + Vector3.up * 1.6f;

        public void Configure(float fovDeg, float viewDistance)
        {
            FovDeg = fovDeg;
            ViewDistance = viewDistance;
        }

        public bool Evaluate(Vector3 playerChest)
        {
            CanSeePlayer = false;
            Vector3 from = EyePosition;
            Vector3 to = playerChest - from;
            LastRayEnd = playerChest;

            Vector3 flat = new Vector3(to.x, 0f, to.z);
            if (flat.magnitude > ViewDistance) return false;
            Vector3 forward = new Vector3(transform.forward.x, 0f, transform.forward.z);
            if (flat.sqrMagnitude > 1e-6f && Vector3.Angle(forward, flat) > FovDeg * 0.5f) return false;

            int mask = Layers.Mask(Layers.Obstacle, Layers.Player);
            if (Physics.Raycast(from, to.normalized, out var hit, to.magnitude + 0.5f, mask, QueryTriggerInteraction.Ignore))
            {
                LastRayEnd = hit.point;
                CanSeePlayer = hit.collider.gameObject.layer == Layers.Player;
            }
            return CanSeePlayer;
        }

        public void NotifyDamaged(float time) => forcedAwareUntil = time + ForcedAwareDuration;

        public bool ForcedAware(float now) => now <= forcedAwareUntil;
    }
}
