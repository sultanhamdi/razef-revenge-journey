using UnityEngine;
using UnityEngine.AI;

namespace Razef.AI
{
    /// <summary>Walks the level's patrol points in order, pausing briefly at each.
    /// Automatically skips unreachable/partial waypoints and includes a stuck detector + local wander fallback so
    /// idle enemies never freeze in place.</summary>
    public sealed class PatrolState : EnemyState
    {
        const float WaitAtPoint = 1f;
        const float StuckTimeout = 1.5f;
        const float ProgressThreshold = 0.25f;
        const float ImmediateAdvanceDistance = 1.2f;

        int index = -1;
        float waitLeft;
        float stuckTimer;
        Vector3 lastProgressPos;

        public PatrolState(EnemyBrain brain) : base(brain) { }

        public override string Label => "PATROL";
        public override string Target => "Patrol";

        public override void Enter()
        {
            var points = Brain.Level != null ? Brain.Level.patrolPoints : null;
            waitLeft = 0f;
            ResetProgress();
            if (points == null || points.Length == 0)
            {
                if (!TryWanderNearby()) Motor.Stop();
                return;
            }
            if (index < 0 || index >= points.Length)
            {
                index = Nearest(points);
                if (points.Length > 1 && FlatDistance(Self.position, points[index].position) <= ImmediateAdvanceDistance)
                    index = (index + 1) % points.Length;
            }
            TryMoveToReachablePoint(points);
        }

        public override void Tick(float dt)
        {
            var points = Brain.Level != null ? Brain.Level.patrolPoints : null;
            if (points == null || points.Length == 0)
            {
                if (Motor.HasArrived(0.5f))
                {
                    if (waitLeft <= 0f) waitLeft = WaitAtPoint;
                    waitLeft -= dt;
                    if (waitLeft <= 0f) TryWanderNearby();
                }
                return;
            }

            if (!Motor.HasArrived(0.5f))
            {
                var agent = Motor.Agent;
                bool pathBroken = agent.isOnNavMesh && !agent.pathPending
                    && (!agent.hasPath || agent.pathStatus != NavMeshPathStatus.PathComplete);

                if (FlatDistance(Self.position, lastProgressPos) >= ProgressThreshold)
                {
                    ResetProgress();
                }
                else
                {
                    stuckTimer += dt;
                }

                if (pathBroken || stuckTimer >= StuckTimeout)
                {
                    index = (index + 1) % points.Length;
                    TryMoveToReachablePoint(points);
                }
                return;
            }

            if (waitLeft <= 0f) waitLeft = WaitAtPoint;
            waitLeft -= dt;
            if (waitLeft > 0f) return;

            index = (index + 1) % points.Length;
            TryMoveToReachablePoint(points);
        }

        void TryMoveToReachablePoint(Transform[] points)
        {
            ResetProgress();
            for (int attempt = 0; attempt < points.Length; attempt++)
            {
                int candidate = (index + attempt) % points.Length;
                if (points[candidate] == null) continue;
                if (Motor.MoveTo(points[candidate].position))
                {
                    index = candidate;
                    return;
                }
            }
            if (!TryWanderNearby()) Motor.Stop();
        }

        bool TryWanderNearby()
        {
            ResetProgress();
            for (int i = 0; i < 6; i++)
            {
                Vector2 offset = Random.insideUnitCircle.normalized * Random.Range(3.5f, 6.5f);
                Vector3 candidate = Self.position + new Vector3(offset.x, 0f, offset.y);
                if (Brain.Level != null && Brain.Level.roomBounds.size.sqrMagnitude > 1f)
                {
                    var b = Brain.Level.roomBounds;
                    candidate.x = Mathf.Clamp(candidate.x, b.min.x + 0.5f, b.max.x - 0.5f);
                    candidate.z = Mathf.Clamp(candidate.z, b.min.z + 0.5f, b.max.z - 0.5f);
                }
                if (NavMesh.SamplePosition(candidate, out var hit, 2f, NavMesh.AllAreas) && Motor.MoveTo(hit.position))
                    return true;
            }
            return false;
        }

        void ResetProgress()
        {
            stuckTimer = 0f;
            lastProgressPos = Self.position;
        }

        static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 d = a - b;
            d.y = 0f;
            return d.magnitude;
        }

        int Nearest(Transform[] points)
        {
            int best = 0;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i] == null) continue;
                float d = FlatDistance(points[i].position, Self.position);
                if (d < bestDistance) { best = i; bestDistance = d; }
            }
            return best;
        }
    }
}
