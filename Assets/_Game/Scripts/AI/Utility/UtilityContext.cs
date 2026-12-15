using UnityEngine;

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
        /// <summary>Flanker has circled for <c>flankPatience</c> seconds without getting behind: it may strike from the side.</summary>
        public bool FlankPatienceExpired;
        /// <summary>Flanker is backing off after a strike (hit-and-run).</summary>
        public bool Retreating;
        /// <summary>Flanker already feinted (or chose not to) since its last strike.</summary>
        public bool FeintDone;
        /// <summary>Vanguard has held in BaitPunish against a stationary player long enough to break the stalemate and strike.</summary>
        public bool BaitPatienceExpired;

        // Squad Tactician orders (design doc §7.6). Role None = no tactician (sandbox/tests): plain archetype behaviour.
        public SquadTactic Tactic;
        public SquadRole Role;
        public bool HasSlot;
        public Vector3 Slot;
        /// <summary>The player is swinging at another squad member.</summary>
        public bool PlayerBusyWithOther;
        /// <summary>The player is swinging at this enemy.</summary>
        public bool PlayerTargetingMe;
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
