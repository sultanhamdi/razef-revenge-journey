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

        const float RetreatRadiusScale = 1.8f;

        const float FeintDistance = 1.8f;

        public override string Label => Brain.Feinting ? "FEINT" : Brain.Retreating ? "FLANK (RETREAT)" : "FLANK";
        public override string Target => "Flank Point";

        public Vector3 CurrentPoint { get; private set; }
        bool feintStarted;

        public override void Enter() => repathLeft = 0f;

        public override void Tick(float dt)
        {
            // Feint (design doc §7.6): lunge in glowing like a real strike, then break off. Baits the player's dodge,
            // whose cooldown is the opening for the real strike.
            if (Brain.Feinting)
            {
                if (!feintStarted)
                {
                    feintStarted = true;
                    Brain.Attack.ShowTelegraph(true);
                }
                Vector3 toSelf = Self.position - PlayerPosition;
                toSelf.y = 0f;
                if (toSelf.sqrMagnitude > 1e-4f) TryMove(PlayerPosition + toSelf.normalized * FeintDistance);
                return;
            }
            if (feintStarted)
            {
                feintStarted = false;
                Brain.EndFeint();
                repathLeft = 0f;
            }

            repathLeft -= dt;
            if (repathLeft > 0f) return;
            bool useML = !Brain.Retreating && Brain.LastContext.CanSeePlayer
                && Brain.SquadMLAgent != null && Brain.SquadMLAgent.IsInferenceActive;
            repathLeft = useML ? 0.15f : RepathInterval;
            if (useML)
            {
                Vector3 mlDir = Brain.SquadMLAgent.DesiredWorldDirection;
                if (mlDir.sqrMagnitude > 0.12f && Motor.TryMoveInDirection(mlDir, 2.2f, 0.9f))
                {
                    CurrentPoint = Motor.Destination;
                    return;
                }
            }
            Repath();
        }

        void Repath()
        {
            var context = Brain.LastContext;
            var player = context.Player;

            int side = Brain.Squad.FlankSide(Brain);
            if (Brain.Retreating)
            {
                // Hit-and-run: break off to a wide point on the (already flipped) flank before circling in again.
                float wide = Mathf.Clamp(Tuning.flankAngle + Brain.FlankAngleOffset, 90f, 180f);
                if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, wide, Tuning.flankRadius * RetreatRadiusScale))) return;
            }
            else if (FlankerScorer.HasOpening(context) && Brain.AttackReady && context.HasAttackToken)
            {
                Vector3 fromPlayer = Self.position - player.Position;
                fromPlayer.y = 0f;
                if (fromPlayer.sqrMagnitude > 1e-4f && TryMove(player.Position + fromPlayer.normalized * CloseInDistance)) return;
            }
            else if (context.Role == SquadRole.Pincer && context.HasSlot && context.Tactic != SquadTactic.Press && TryMove(context.Slot))
            {
                return; // the tactician's slot opposite the Anchor: the player can't face both
            }

            float angle = Mathf.Clamp(Tuning.flankAngle + Brain.FlankAngleOffset, 90f, 180f);
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, angle, Tuning.flankRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, 90f, Tuning.flankRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, angle, FallbackRadius))) return;
            if (TryMove(FlankMath.FlankPoint(player.Position, player.Forward, side, 90f, DirectDistance))) return;
            Motor.Stop();
        }

        public override void Exit()
        {
            if (!feintStarted) return;
            feintStarted = false;
            Brain.EndFeint();
        }

        bool TryMove(Vector3 point)
        {
            if (!Motor.MoveTo(point)) return false;
            CurrentPoint = Motor.Destination;
            return true;
        }
    }
}
