namespace Razef.AI
{
    /// <summary>Flanker: one quick strike from beside/behind for ×1.5 damage, then it swaps its flank angle so the next
    /// approach comes from somewhere new (hit-and-run, design doc §7.3).</summary>
    public sealed class BackstabState : EnemyState
    {
        bool struck;

        public BackstabState(EnemyBrain brain) : base(brain) { }

        public override string Label => "BACKSTAB";
        public override string Target => "Player";

        public override void Enter()
        {
            struck = false;
            Brain.Squad.Tokens.Request(Brain);
            Motor.Stop();
        }

        public override void Tick(float dt)
        {
            if (struck || Brain.Attack.IsBusy) return;
            Motor.FaceImmediate(PlayerPosition);
            Brain.Attack.StartMelee(Def.windup, Def.attackRange, Def.damage, Tuning.backstabMultiplier, true);
            Brain.FlipFlankOffset();
            struck = true;
        }

        public override void Exit() => Brain.Squad.Tokens.Release(Brain);
    }
}
