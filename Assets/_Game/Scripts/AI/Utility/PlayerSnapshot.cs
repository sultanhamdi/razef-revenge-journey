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
    }
}
