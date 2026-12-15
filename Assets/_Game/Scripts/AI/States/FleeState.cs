using UnityEngine;

namespace Razef.AI
{
    /// <summary>Shooter: backs 6 units away from a player who got too close, trying straight away, then ±45°, then ±90°
    /// (design doc §7.3), while still facing the player so it keeps line of sight and can shoot again once clear.
    /// If every direction is blocked (cornered) it stops and blocks Flee for a moment, so the next decision falls back
    /// to shooting point-blank instead of freezing in FLEE.</summary>
    public sealed class FleeState : EnemyState
    {
        const float FleeDistance = 6f;
        const float RepathInterval = 0.3f;
        const float BlockedFor = 1.5f;
        static readonly float[] Angles = { 0f, 45f, -45f, 90f, -90f };

        float repathLeft;

        public FleeState(EnemyBrain brain) : base(brain) { }

        public override string Label => "FLEE";
        public override string Target => "Player";

        public override void Enter() => repathLeft = 0f;

        public override void Tick(float dt)
        {
            repathLeft -= dt;
            if (repathLeft <= 0f)
            {
                repathLeft = RepathInterval;
                Repath();
            }
            Motor.Face(PlayerPosition);
        }

        void Repath()
        {
            if (Brain.LastContext.CanSeePlayer && Brain.SquadMLAgent != null && Brain.SquadMLAgent.IsInferenceActive)
            {
                Vector3 mlDir = Brain.SquadMLAgent.DesiredWorldDirection;
                if (mlDir.sqrMagnitude > 0.12f && Motor.TryMoveInDirection(mlDir, 2.6f, 0.9f))
                    return;
            }
            Vector3 away = Self.position - PlayerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = -Self.forward;
            away.Normalize();
            foreach (float angle in Angles)
                if (Motor.MoveTo(Self.position + Quaternion.Euler(0f, angle, 0f) * away * FleeDistance)) return;
            Motor.Stop();
            Brain.BlockFlee(BlockedFor);
        }
    }
}
