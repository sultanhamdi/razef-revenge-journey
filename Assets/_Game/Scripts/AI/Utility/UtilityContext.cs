namespace Razef.AI
{
    /// <summary>Everything a scorer may look at, gathered once per decision tick by EnemyBrain.</summary>
    public struct UtilityContext
    {
        public bool CanSeePlayer;
        /// <summary>Own line of sight, recently damaged, or a squad sighting within the share window.</summary>
        public bool IsAware;
        /// <summary>Has a LastKnownPosition that hasn't been forgotten yet.</summary>
        public bool HasMemory;
        public bool PlayerApproaching;
        public bool HasValidCover;
        public bool CoverFatigued;
        public bool InAttackRange;
        public bool HasAttackToken;
        public bool IsBehindPlayer;
        public bool AttackReady;
        /// <summary>Every flee direction was off the NavMesh recently (cornered) — Flee must not win again.</summary>
        public bool FleeBlocked;
        public float DistanceToPlayer;
        public float SelfHpPercent;
        public float AttackRange;
        public PlayerSnapshot Player;

        // Dragon (design doc §18): each strike has its own range and cooldown.
        public bool ClawReady;
        public bool BreathReady;
        public bool GustReady;
        public float ClawRange;
        public float BreathRange;
        public float GustRange;
    }
}
