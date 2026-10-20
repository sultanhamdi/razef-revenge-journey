using UnityEngine;

namespace Razef.AI
{
    /// <summary>Dragon approach: closes to 70% of claw range and faces the player, or walks to where it last saw them.</summary>
    public sealed class BossChaseState : EnemyState
    {
        const float RepathInterval = 0.25f;
        const float ArriveSlack = 0.25f;

        float repathLeft;

        public BossChaseState(EnemyBrain brain) : base(brain) { }

        public override string Label => Brain.Enraged ? "CHASE (ENRAGED)" : "CHASE";
        public override string Target => "Player";

        public override void Enter() => repathLeft = 0f;

        public override void Tick(float dt)
        {
            var context = Brain.LastContext;
            float desired = Def.boss.claw.range * 0.7f;
            bool knows = context.CanSeePlayer || context.IsAware;
            if (knows && FlatDistanceToPlayer() <= desired + ArriveSlack)
            {
                Motor.Stop();
                Motor.Face(PlayerPosition);
                return;
            }

            repathLeft -= dt;
            if (repathLeft > 0f) return;
            repathLeft = RepathInterval;
            if (!knows)
            {
                Motor.MoveTo(Brain.Memory.LastKnownPosition);
                return;
            }
            Vector3 away = Self.position - PlayerPosition;
            away.y = 0f;
            if (away.sqrMagnitude < 1e-4f) away = -Self.forward;
            if (!Motor.MoveTo(PlayerPosition + away.normalized * desired)) Motor.MoveTo(PlayerPosition);
        }
    }
}
