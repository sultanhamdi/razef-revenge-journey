using UnityEngine;

namespace Razef.Combat
{
    public enum Team
    {
        Player,
        Enemy,
    }

    public struct DamageInfo
    {
        public float Amount;
        public Vector3 SourcePosition;
        public GameObject Instigator;
        public float Knockback;
        public bool IsBackstab;
        /// <summary>From an area the target stands in (fire pool, trap): SourcePosition is the area's centre, not where
        /// the hit came from. The player's hit feedback only flashes for it (no direction, no shake).</summary>
        public bool FromArea;
        /// <summary>Caught by the player's guard (spec 2026-12-11 §2): the amount is already reduced.</summary>
        public bool Blocked;
    }

    public interface IKnockbackReceiver
    {
        void ApplyKnockback(Vector3 direction, float force);
    }

    /// <summary>Can be knocked off balance for a moment (spec 2026-12-12 ciri khas §5).</summary>
    public interface IStaggerReceiver
    {
        void Stagger(float seconds);
    }
}
