using UnityEngine;

namespace Razef.AI
{
    /// <summary>Flanker: never walks straight at the player — it targets a NavMesh point beside/behind the player on
    /// its assigned side, re-evaluated every 0.5 s; once behind with its strike ready it closes in (design doc §7.3).</summary>
    public sealed class FlankState : EnemyState
    {
        const float RepathInterval = 0.5f;
        const float FallbackRadius = 2.5f;
        const float DirectDistance = 2f;
        const float CloseInDistance = 1f;

        float repathLeft;

        public FlankState(EnemyBrain brain) : base(brain) { }

        public override string Label => "FLANK";
        public override string Target => "Flank Point";

        public Vector3 CurrentPoint { get; private set; }

        public override void Enter() => repathLeft = 0f;

        public override void Tick(float dt)
        {
            repathLeft -= dt;
            if (repathLeft > 0f) return;
            repathLeft = RepathInterval;
            Repath();
        }

        void Repath()
        {
            var context = Brain.LastContext;
            var player = context.Player;

            if (context.IsBehindPlayer && Brain.AttackReady && context.HasAttackToken)
            {
                Vector3 fromPlayer = Self.position - player.Position;
                fromPlayer.y = 0f;
                if (fromPlayer.sqrMagnitude > 1e-4f && TryMove(player.Position + fromPlayer.normalized * CloseInDistance)) return;
            }

            int side = Brain.Squad.FlankSide(Brain);
            float angle = Mathf.Clamp(Tuning.flankAngle + Brain.FlankAngleOffset, 90f, 180f);
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, angle, Tuning.flankRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, 90f, Tuning.flankRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, angle, FallbackRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, 90f, DirectDistance))) return;
            Motor.Stop();
        }

        bool TryMove(Vector3 point)
        {
            if (!Motor.MoveTo(point)) return false;
            CurrentPoint = Motor.Destination;
            return true;
        }
    }
}
