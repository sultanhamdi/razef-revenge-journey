using UnityEngine;

namespace Razef.AI
{
    /// <summary>Shooter: stands and fires dodgeable projectiles; backs off toward the 8–12 band when the player is
    /// closer than 8 (design doc §7.3).</summary>
    public sealed class ShootState : EnemyState
    {
        const float IdealMin = 8f;
        const float BackOffTo = 10f;
        const float RepathInterval = 0.5f;
        const float AimHeight = 1.2f;

        float repathLeft;

        public ShootState(EnemyBrain brain) : base(brain) { }

        public override string Label => "SHOOT";
        public override string Target => "Player";

        public override void Enter()
        {
            Motor.Stop();
            repathLeft = 0f;
        }

        public override void Tick(float dt)
        {
            float distance = FlatDistanceToPlayer();
            repathLeft -= dt;
            if (distance < IdealMin)
            {
                if (repathLeft <= 0f)
                {
                    repathLeft = RepathInterval;
                    Vector3 away = Self.position - PlayerPosition;
                    away.y = 0f;
                    if (away.sqrMagnitude < 1e-4f || !Motor.MoveTo(PlayerPosition + away.normalized * BackOffTo)) Motor.Stop();
                }
            }
            else if (repathLeft <= 0f)
            {
                Motor.Stop();
            }

            Motor.Face(PlayerPosition);
            if (Brain.LastContext.CanSeePlayer && Brain.AttackReady)
                Brain.Attack.FireProjectile(PlayerPosition + Vector3.up * AimHeight, Def.damage, Def.projectileSpeed, Def.attackRange);
        }
    }
}
