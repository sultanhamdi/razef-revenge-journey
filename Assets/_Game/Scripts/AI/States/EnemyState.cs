using Razef.Player;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>One FSM state; EnemyBrain switches to the state of the winning utility action.</summary>
    public abstract class EnemyState
    {
        protected readonly EnemyBrain Brain;

        protected EnemyState(EnemyBrain brain) { Brain = brain; }

        public abstract string Label { get; }
        public abstract string Target { get; }

        public virtual void Enter() { }
        public virtual void Tick(float dt) { }
        public virtual void Exit() { }

        protected EnemyDefinition Def => Brain.Definition;
        protected UtilityTuning Tuning => Brain.Definition.tuning;
        protected EnemyMotor Motor => Brain.Motor;
        protected PlayerCombat Player => Brain.Player;
        protected Vector3 PlayerPosition => Brain.Player.transform.position;
        protected Transform Self => Brain.transform;

        protected float FlatDistanceToPlayer()
        {
            Vector3 d = PlayerPosition - Self.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
