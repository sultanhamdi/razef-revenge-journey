using UnityEngine;

namespace Razef.AI
{
    /// <summary>Shooter: stands and fires dodgeable projectiles; backs off toward the 8–12 band when the player is
    /// closer than 8 (design doc §7.3). Each shot is telegraphed by a short glow and aimed where the player is heading.</summary>
    public sealed class ShootState : EnemyState
    {
        const float IdealMin = 8f;
        const float BackOffTo = 10f;
        const float RepathInterval = 0.5f;
        const float AimHeight = 1.2f;

        float repathLeft;

        public ShootState(EnemyBrain brain) : base(brain) { }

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
            if (Brain.LastContext.CanSeePlayer && Brain.SquadMLAgent != null && Brain.SquadMLAgent.IsInferenceActive)
            {
                if (repathLeft <= 0f)
                {
                    repathLeft = 0.2f;
                    Vector3 mlDir = Brain.SquadMLAgent.DesiredWorldDirection;
                    if (mlDir.sqrMagnitude > 0.12f)
                    {
                        if (!Motor.TryMoveInDirection(mlDir, 2.2f, 0.9f)) Motor.Stop();
                    }
                    else Motor.Stop();
                }
            }
            else if (distance < IdealMin)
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
            {
                // Suppress & Advance (design doc §7.6): a 3-shot fan that closes the player's sidestep while the
                // melee members walk in. Each projectile deals suppressDamageScale (60%) of a normal shot.
                bool suppress = Brain.LastContext.Tactic == SquadTactic.SuppressAdvance;
                Brain.Attack.StartShot(Tuning.shotWindup * Brain.Difficulty.WindupScale, PredictedAim,
                    Brain.ScaledDamage * (suppress ? Tuning.suppressDamageScale : 1f), Def.projectileSpeed, Def.attackRange,
                    suppress ? Tuning.suppressCount : 1, Tuning.suppressSpreadDeg);
            }
        }

        public override string Label => Brain.LastContext.Tactic == SquadTactic.SuppressAdvance ? "SUPPRESS" : "SHOOT";

        /// <summary>Read when the windup ends: leads the player's current velocity by the DDA aim-lead share (§7.5).</summary>
        Vector3 PredictedAim()
        {
            var p = Player.GetSnapshot();
            return AimMath.Lead(Self.position, p.Position, p.Velocity, Def.projectileSpeed, Brain.Difficulty.AimLead)
                + Vector3.up * AimHeight;
        }
    }
}
