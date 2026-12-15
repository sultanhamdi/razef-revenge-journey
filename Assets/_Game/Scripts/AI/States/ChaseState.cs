using UnityEngine;

namespace Razef.AI
{
    /// <summary>Vanguard chase. It closes to striking distance when it can get an attack token, otherwise surrounds the
    /// player at a distance (design doc §7.4). Against a dangerous melee player (low aggression) it holds at a safe
    /// distance until the player's attack is on cooldown; high aggression ignores that (design doc §7.3).</summary>
    public sealed class ChaseState : EnemyState
    {
        const float RepathInterval = 0.25f;
        const float SurroundDistance = 3f;
        const float ArriveSlack = 0.25f;

        float repathLeft;
        bool holding;
        float strafeLeft;
        float strafeSign = 1f;
        bool strafing;

        public ChaseState(EnemyBrain brain) : base(brain) { }

        public override string Label => Brain.LastContext.Role switch
        {
            SquadRole.Pincer => "PINCER",
            SquadRole.Anchor when holding && Brain.LastContext.Tactic == SquadTactic.BaitPunish => "BAIT",
            SquadRole.Anchor => holding ? "ANCHOR (HOLD)" : "ANCHOR",
            _ => holding ? "CHASE (HOLD)" : "CHASE",
        };
        public override string Target => "Player";

        /// <summary>How close to stand: 60% of attack range with a token, the surround ring without one.</summary>
        float DesiredDistance(bool hasToken) => hasToken ? Def.attackRange * 0.6f : SurroundDistance;

        public override void Enter()
        {
            repathLeft = 0f;
            holding = false;
            strafing = false;
            strafeLeft = Tuning.strafeInterval * Random.Range(0.3f, 1f);
            strafeSign = Random.value < 0.5f ? -1f : 1f;
        }

        public override void Tick(float dt)
        {
            var context = Brain.LastContext;
            holding = VanguardScorer.ShouldHold(context, Tuning);
            float distance = FlatDistanceToPlayer();
            bool knowsWherePlayerIs = context.CanSeePlayer || context.IsAware;

            // Pincer Vanguard (design doc §7.6): circle to the tactician's slot opposite the Anchor before closing in.
            if (context.Role == SquadRole.Pincer && context.HasSlot && knowsWherePlayerIs && !context.InAttackRange)
            {
                repathLeft -= dt;
                if (repathLeft <= 0f)
                {
                    repathLeft = RepathInterval;
                    Motor.MoveTo(context.Slot);
                }
                if (Motor.HasArrived(0.5f)) Motor.Face(PlayerPosition);
                return;
            }

            float desired = holding ? context.Player.Reach + Tuning.holdExtraDistance : DesiredDistance(context.HasAttackToken);

            // Cooperative RL steering (VanguardRL .onnx, modulated by DDA Skill): active in the mid-range tactical
            // positioning band (between final strike close-in and 5.5 m) with direct line of sight. Once inside
            // strike-engage distance with a token, drop into direct close-in + facing so Attack triggers immediately.
            float rlMinDistance = (!holding && context.HasAttackToken) ? Def.attackRange * 1.4f : desired + 0.5f;
            if (context.CanSeePlayer && distance > rlMinDistance && distance <= 5.5f && Brain.SquadMLAgent != null
                && Brain.SquadMLAgent.IsInferenceActive && context.Role != SquadRole.Pincer)
            {
                repathLeft -= dt;
                if (repathLeft <= 0f)
                {
                    repathLeft = 0.15f;
                    Vector3 mlDir = Brain.SquadMLAgent.DesiredWorldDirection;
                    if (mlDir.sqrMagnitude > 0.12f)
                    {
                        if (!Motor.TryMoveInDirection(mlDir, 2.2f, 0.9f))
                            MoveToRing(desired);
                    }
                    else
                    {
                        Motor.Stop();
                    }
                }
                if (Motor.Agent.isStopped || Motor.HasArrived(0.35f))
                    Motor.Face(PlayerPosition);
                return;
            }

            // Inside final strike-in range: close straight to striking distance and face the player so FOV/CanSeePlayer
            // immediately allows Attack instead of hovering or turning sideways.
            if (knowsWherePlayerIs && !holding && context.HasAttackToken && distance <= Def.attackRange + 0.35f)
            {
                if (distance > desired + ArriveSlack)
                {
                    repathLeft -= dt;
                    if (repathLeft <= 0f)
                    {
                        repathLeft = 0.15f;
                        MoveToRing(desired);
                    }
                }
                else
                {
                    Motor.Stop();
                }
                Motor.Face(PlayerPosition);
                return;
            }
            if (knowsWherePlayerIs && distance <= desired + ArriveSlack)
            {
                // Waiting for a token (or holding off a dangerous melee player): step around the ring instead of
                // standing still, so the squad keeps moving and spreads out (design doc §7.5).
                bool waiting = holding || !context.HasAttackToken;
                strafeLeft -= dt;
                if (waiting && strafeLeft <= 0f)
                {
                    strafeLeft = Tuning.strafeInterval * Random.Range(0.75f, 1.25f);
                    if (Random.value < 0.3f) strafeSign = -strafeSign;
                    strafing = Strafe(desired);
                    Motor.Face(PlayerPosition);
                    return;
                }
                if (waiting && strafing && !Motor.HasArrived())
                {
                    Motor.Face(PlayerPosition);
                    return;
                }
                strafing = false;
                Motor.Stop();
                Motor.Face(PlayerPosition);
                if (distance < desired - 0.5f) MoveToRing(desired);
                return;
            }
            strafing = false;

            repathLeft -= dt;
            if (repathLeft > 0f) return;
            repathLeft = RepathInterval;
            if (knowsWherePlayerIs) MoveToRing(desired);
            else Motor.MoveTo(Brain.Memory.LastKnownPosition);
        }

        bool Strafe(float radius)
        {
            Vector3 away = Self.position - PlayerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) return false;
            Vector3 dir = Quaternion.Euler(0f, strafeSign * Tuning.strafeStepDeg, 0f) * away.normalized;
            if (Motor.MoveTo(PlayerPosition + dir * radius)) return true;
            strafeSign = -strafeSign; // wall on this side: go the other way next time
            return false;
        }

        void MoveToRing(float radius)
        {
            Vector3 away = Self.position - PlayerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = -Self.forward;
            if (!Motor.MoveTo(PlayerPosition + away.normalized * radius)) Motor.MoveTo(PlayerPosition);
        }
    }
}
