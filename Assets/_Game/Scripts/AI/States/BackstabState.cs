namespace Razef.AI
{
    /// <summary>Flanker: one quick strike, ×1.5 from behind or ×1 from the side once its flank patience ran out. Then it
    /// swaps its flank angle and backs off for a moment, so the next approach comes from somewhere new (hit-and-run,
    /// design doc §7.3, §7.5).</summary>
    public sealed class BackstabState : EnemyState
    {
        bool struck;
        bool fromBehind;

        public BackstabState(EnemyBrain brain) : base(brain) { }

        public override string Label => fromBehind ? "BACKSTAB" : "STRIKE";
        public override string Target => "Player";

        public override void Enter()
        {
            struck = false;
            fromBehind = Brain.LastContext.IsBehindPlayer;
            Brain.Squad.Tokens.Request(Brain, UnityEngine.Time.time);
            Motor.Stop();
        }

        public override void Tick(float dt)
        {
            if (struck || Brain.Attack.IsBusy) return;
            Motor.FaceImmediate(PlayerPosition);
            float multiplier = fromBehind ? Tuning.backstabMultiplier : 1f;
            int animIndex = fromBehind ? 1 : 0; // attack_2 (cross-slash) for backstab, attack_1 for side strike
            Brain.Attack.StartMelee(Brain.ScaledWindup, Def.attackRange, Brain.ScaledDamage, multiplier, fromBehind, animIndex);
            Brain.OnBackstabbed();
            struck = true;
        }

        public override void Exit() => Brain.Squad.Tokens.Release(Brain, UnityEngine.Time.time);
    }
}
