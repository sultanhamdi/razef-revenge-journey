using UnityEngine;

namespace Razef.AI
{
    /// <summary>What every enemy reads about the player each decision tick — this is how MathGate picks
    /// change enemy behaviour (design doc §7.2).</summary>
    public struct PlayerSnapshot
    {
        public Vector3 Position;
        public Vector3 Forward;
        public Vector3 Velocity;
        public float Defense;
        public float HpPercent;
        public float Damage;
        public float Reach;
        public float AttackCooldownRemaining;
        public bool IsMelee;
        /// <summary>Direction of the player's latest attack (design doc §7.6: who is being swung at).</summary>
        public Vector3 AttackDirection;
        /// <summary>&gt; 0 right after a dodge: the player can't dodge again yet, an opening.</summary>
        public float DodgeCooldownRemaining;

        /// <summary>The player just attacked or dodged and can't react yet (design doc §7.6).</summary>
        public bool InOpening => AttackCooldownRemaining > 0f || DodgeCooldownRemaining > 0f;
    }
}
