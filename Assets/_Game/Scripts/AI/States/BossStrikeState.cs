using UnityEngine;

namespace Razef.AI
{
    /// <summary>One dragon strike (claw, fire breath or wing gust): turns to the player, then starts the strike once its
    /// cooldown allows. The strike locks its direction, so it only starts when the dragon roughly faces the player.</summary>
    public sealed class BossStrikeState : EnemyState
    {
        const float AimTolerance = 25f;

        readonly BossMove move;

        public BossStrikeState(EnemyBrain brain, BossMove move) : base(brain) { this.move = move; }

        public override string Label => move switch
        {
            BossMove.Claw => "CLAW",
            BossMove.FireBreath => "FIRE BREATH",
            _ => "WING GUST",
        } + (Brain.Enraged ? " (ENRAGED)" : "");

        public override string Target => "Player";

        public override void Enter() => Motor.Stop();

        public override void Tick(float dt)
        {
            if (Brain.Attack.IsBusy) return;
            Motor.Face(PlayerPosition);
            Vector3 to = PlayerPosition - Self.position;
            to.y = 0f;
            bool circle = Def.boss.For(move).angle >= 360f;
            if (!circle && to.sqrMagnitude > 1e-4f && Vector3.Angle(Self.forward, to) > AimTolerance) return;
            Brain.TryBossMove(move);
        }
    }
}
