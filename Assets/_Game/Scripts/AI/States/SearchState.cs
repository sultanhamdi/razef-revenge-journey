using UnityEngine;

namespace Razef.AI
{
    /// <summary>Goes to LastKnownPosition, looks around, then forgets (design doc §7.2).</summary>
    public sealed class SearchState : EnemyState
    {
        const float LookAroundDuration = 1.5f;
        const float LookTurnSpeed = 180f;

        float lookLeft;
        bool arrived;

        public SearchState(EnemyBrain brain) : base(brain) { }

        public override string Label => "SEARCH";
        public override string Target => "Last Known Pos";

        public override void Enter()
        {
            arrived = false;
            lookLeft = LookAroundDuration;
            if (!Brain.Memory.HasPosition || !Motor.MoveTo(Brain.Memory.LastKnownPosition)) arrived = true;
        }

        public override void Tick(float dt)
        {
            if (!arrived)
            {
                // Keep heading to the freshest known position (squad reports may update it).
                if (Brain.Memory.HasPosition && Vector3.Distance(Motor.Destination, Brain.Memory.LastKnownPosition) > 1f)
                    Motor.MoveTo(Brain.Memory.LastKnownPosition);
                arrived = Motor.HasArrived(0.6f);
                if (arrived) Motor.Stop();
                return;
            }

            Self.Rotate(0f, LookTurnSpeed * dt, 0f);
            lookLeft -= dt;
            if (lookLeft <= 0f) Brain.Memory.Forget();
        }
    }
}
