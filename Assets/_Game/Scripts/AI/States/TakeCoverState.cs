namespace Razef.AI
{
    /// <summary>Shooter: reserves the nearest cover point hidden from the player and moves there; re-selects if the
    /// player's position exposes it (design doc §7.3).</summary>
    public sealed class TakeCoverState : EnemyState
    {
        const float RecheckInterval = 0.5f;

        float recheckLeft;

        public TakeCoverState(EnemyBrain brain) : base(brain) { }

        public override string Label => "TAKE COVER";
        public override string Target => "Cover";

        public override void Enter()
        {
            recheckLeft = 0f;
            Reselect();
        }

        public override void Tick(float dt)
        {
            recheckLeft -= dt;
            if (recheckLeft <= 0f)
            {
                recheckLeft = RecheckInterval;
                var cover = Brain.Squad.CoverOf(Brain);
                if (cover == null || !cover.IsHiddenFrom(Brain.PlayerChest)) Reselect();
            }
            if (Motor.HasArrived()) Motor.Face(PlayerPosition);
        }

        public override void Exit() => Brain.Squad.ReleaseCover(Brain);

        void Reselect()
        {
            Brain.Squad.ReserveCover(Brain, Brain.PlayerChest);
            var cover = Brain.Squad.CoverOf(Brain);
            if (cover != null) Motor.MoveTo(cover.Position);
        }
    }
}
