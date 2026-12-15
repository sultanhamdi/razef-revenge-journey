using Razef.Combat;
using UnityEngine;
using UnityEngine.AI;

namespace Razef.AI
{
    /// <summary>NavMeshAgent wrapper (design doc §7.2). Knockback is applied with agent.Move, clamped by
    /// NavMesh.Raycast so an enemy can never be pushed off the mesh.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class EnemyMotor : MonoBehaviour, IKnockbackReceiver
    {
        const float SampleRadius = 1.5f;
        const float KnockbackDuration = 0.15f;
        const float KnockbackDistancePerForce = 0.25f;
        const float TurnSpeed = 540f;

        static readonly Vector3[] NoCorners = new Vector3[0];

        NavMeshAgent agent;
        Vector3 knockbackVelocity;
        float knockbackTimeLeft;

        public NavMeshAgent Agent => agent;
        public Vector3 Destination { get; private set; }
        public bool IsKnockedBack => knockbackTimeLeft > 0f;
        public Vector3[] PathCorners => agent != null && agent.isOnNavMesh && agent.hasPath ? agent.path.corners : NoCorners;

        void Awake() => agent = GetComponent<NavMeshAgent>();

        float knockbackScale = 1f;

        public void Configure(float speed, float knockbackScale = 1f)
        {
            this.knockbackScale = knockbackScale;
            agent.speed = speed;
            agent.acceleration = 30f;
            agent.angularSpeed = 720f;
            agent.stoppingDistance = 0.1f;
        }

        /// <summary>False when the target isn't near the NavMesh; the current destination is then left unchanged.</summary>
        public bool MoveTo(Vector3 target)
        {
            if (!agent.isOnNavMesh || !IsFinite(target)) return false;
            if (!NavMesh.SamplePosition(target, out var hit, SampleRadius, NavMesh.AllAreas)) return false;
            agent.isStopped = false;
            agent.updateRotation = true;
            if (!agent.SetDestination(hit.position)) return false;
            Destination = hit.position;
            return true;
        }

        /// <summary>NavMesh-safe directional steering for RL policies: checks <see cref="NavMesh.Raycast"/> before moving
        /// so wall-blind neural outputs never push an enemy into a wall/pillar to walk in place. Returns false when
        /// clearance in <paramref name="direction"/> is below <paramref name="minClearance"/>.</summary>
        public bool TryMoveInDirection(Vector3 direction, float lookAhead, float minClearance = 0.85f)
        {
            direction.y = 0f;
            if (!agent.isOnNavMesh || !IsFinite(direction) || direction.sqrMagnitude < 1e-4f) return false;
            Vector3 dir = direction.normalized;
            Vector3 from = transform.position;
            Vector3 desired = from + dir * lookAhead;
            Vector3 target = desired;
            if (NavMesh.Raycast(from, desired, out var hit, NavMesh.AllAreas))
            {
                Vector3 toHit = hit.position - from;
                toHit.y = 0f;
                if (toHit.magnitude < minClearance) return false;
                target = from + dir * Mathf.Max(0.4f, toHit.magnitude - 0.25f);
            }
            return MoveTo(target);
        }

        public void Stop()
        {
            if (agent == null || !agent.isOnNavMesh) return;
            agent.isStopped = true;
            agent.ResetPath();
            Destination = transform.position;
        }

        public bool HasArrived(float tolerance = 0.3f)
        {
            if (!agent.isOnNavMesh || agent.pathPending) return false;
            Vector3 d = Destination - transform.position;
            d.y = 0f;
            return d.magnitude <= tolerance + agent.stoppingDistance + 0.2f;
        }

        /// <summary>Turns toward <paramref name="point"/> at a fixed rate (call every frame while stationary).</summary>
        public void Face(Vector3 point)
        {
            Vector3 look = point - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude < 1e-4f) return;
            agent.updateRotation = false;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), TurnSpeed * Time.deltaTime);
        }

        public void FaceImmediate(Vector3 point)
        {
            Vector3 look = point - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(look);
        }

        public void ApplyKnockback(Vector3 direction, float force)
        {
            direction.y = 0f;
            force *= knockbackScale;
            if (force <= 0f || direction.sqrMagnitude < 1e-6f) return;
            knockbackVelocity = direction.normalized * (force * KnockbackDistancePerForce / KnockbackDuration);
            knockbackTimeLeft = KnockbackDuration;
        }

        void Update()
        {
            if (knockbackTimeLeft <= 0f || !agent.isOnNavMesh) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float step = Mathf.Min(dt, knockbackTimeLeft);
            knockbackTimeLeft -= step;
            Vector3 from = transform.position;
            Vector3 to = from + knockbackVelocity * step;
            if (NavMesh.Raycast(from, to, out var hit, NavMesh.AllAreas)) to = hit.position;
            agent.Move(to - from);
        }

        static bool IsFinite(Vector3 v) => !(float.IsNaN(v.x) || float.IsNaN(v.y) || float.IsNaN(v.z) || float.IsInfinity(v.x) || float.IsInfinity(v.z));
    }
}
