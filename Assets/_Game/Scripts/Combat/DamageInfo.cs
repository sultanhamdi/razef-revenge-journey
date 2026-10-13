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
    }

    public interface IKnockbackReceiver
    {
        void ApplyKnockback(Vector3 direction, float force);
    }
}
