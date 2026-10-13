using UnityEngine;

namespace Razef.AI
{
    /// <summary>Walks the level's patrol points in order, pausing briefly at each.</summary>
    public sealed class PatrolState : EnemyState
    {
        const float WaitAtPoint = 1f;

        int index = -1;
        float waitLeft;

        public PatrolState(EnemyBrain brain) : base(brain) { }

        public override string Label => "PATROL";
        public override string Target => "Patrol";

        public override void Enter()
        {
            var points = Brain.Level != null ? Brain.Level.patrolPoints : null;
            if (points == null || points.Length == 0) { Motor.Stop(); return; }
            if (index < 0) index = Nearest(points);
            waitLeft = 0f;
            Motor.MoveTo(points[index].position);
        }

        public override void Tick(float dt)
        {
            var points = Brain.Level != null ? Brain.Level.patrolPoints : null;
            if (points == null || points.Length == 0) return;
            if (!Motor.HasArrived())
            {
                // The path can be dropped (warp, knockback off a ledge, failed repath): ask again instead of idling forever.
                var agent = Motor.Agent;
                if (agent.isOnNavMesh && !agent.pathPending && !agent.hasPath) Motor.MoveTo(points[index].position);
                return;
            }

            if (waitLeft <= 0f) waitLeft = WaitAtPoint;
            waitLeft -= dt;
            if (waitLeft > 0f) return;

            index = (index + 1) % points.Length;
            Motor.MoveTo(points[index].position);
        }

        int Nearest(Transform[] points)
        {
            int best = 0;
            float bestDistance = float.PositiveInfinity;
            for (int i = 0; i < points.Length; i++)
            {
                float d = Vector3.Distance(points[i].position, Self.position);
                if (d < bestDistance) { best = i; bestDistance = d; }
            }
            return best;
        }
    }
}
