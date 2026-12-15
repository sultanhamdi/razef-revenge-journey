namespace Razef.AI
{
    /// <summary>Vanguard attack: holds one of the squad's melee tokens while swinging. Releasing it closes the pool for
    /// the DDA token gap, so the next attacker waits its turn (design doc §7.5).</summary>
    public sealed class MeleeAttackState : EnemyState
    {
        public MeleeAttackState(EnemyBrain brain) : base(brain) { }

        public override string Label => "ATTACK";
        public override string Target => "Player";

        public override void Enter()
        {
            Brain.Squad.Tokens.Request(Brain, UnityEngine.Time.time);
            Motor.Stop();
        }

        public override void Tick(float dt)
        {
            if (Brain.Attack.IsBusy) return;
            Motor.Face(PlayerPosition);
            if (!Brain.Squad.Tokens.Holds(Brain))
                Brain.Squad.Tokens.Request(Brain, UnityEngine.Time.time);
            if (Brain.AttackReady && Brain.Squad.Tokens.Holds(Brain))
                Brain.Attack.StartMelee(Brain.ScaledWindup, Def.attackRange, Brain.ScaledDamage, 1f, false);
        }

        public override void Exit() => Brain.Squad.Tokens.Release(Brain, UnityEngine.Time.time);
    }
}
