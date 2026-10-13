namespace Razef.AI
{
    /// <summary>Vanguard attack: holds one of the squad's melee tokens while swinging.</summary>
    public sealed class MeleeAttackState : EnemyState
    {
        public MeleeAttackState(EnemyBrain brain) : base(brain) { }

        public override string Label => "ATTACK";
        public override string Target => "Player";

        public override void Enter()
        {
            Brain.Squad.Tokens.Request(Brain);
            Motor.Stop();
        }

        public override void Tick(float dt)
        {
            if (Brain.Attack.IsBusy) return;
            Motor.Face(PlayerPosition);
            if (Brain.AttackReady)
                Brain.Attack.StartMelee(Def.windup, Def.attackRange, Def.damage, 1f, false);
        }

        public override void Exit() => Brain.Squad.Tokens.Release(Brain);
    }
}
