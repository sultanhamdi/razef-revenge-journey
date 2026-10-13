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

        public ChaseState(EnemyBrain brain) : base(brain) { }

        public override string Label => holding ? "CHASE (HOLD)" : "CHASE";
        public override string Target => "Player";

        /// <summary>How close to stand: 60% of attack range with a token, the surround ring without one.</summary>
        float DesiredDistance(bool hasToken) => hasToken ? Def.attackRange * 0.6f : SurroundDistance;

        public override void Enter()
        {
            repathLeft = 0f;
            holding = false;
        }

        public override void Tick(float dt)
        {
            var context = Brain.LastContext;
            holding = VanguardScorer.ShouldHold(context, Tuning);
            float distance = FlatDistanceToPlayer();
            bool knowsWherePlayerIs = context.CanSeePlayer || context.IsAware;

            float desired = holding ? context.Player.Reach + Tuning.holdExtraDistance : DesiredDistance(context.HasAttackToken);
            if (knowsWherePlayerIs && distance <= desired + ArriveSlack)
            {
                Motor.Stop();
                Motor.Face(PlayerPosition);
                if (distance < desired - 0.5f) MoveToRing(desired);
                return;
            }

            repathLeft -= dt;
            if (repathLeft > 0f) return;
            repathLeft = RepathInterval;
            if (knowsWherePlayerIs) MoveToRing(desired);
            else Motor.MoveTo(Brain.Memory.LastKnownPosition);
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
