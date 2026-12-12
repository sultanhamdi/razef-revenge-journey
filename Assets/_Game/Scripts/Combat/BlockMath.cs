using UnityEngine;

namespace Razef.Combat
{
    /// <summary>Which hits a raised guard catches (spec 2026-12-11 §2): from within <see cref="HalfAngle"/>° of the
    /// player's facing, and not an area hit or a backstab. A caught hit keeps <see cref="DamageKept"/> of its damage.</summary>
    public static class BlockMath
    {
        public const float HalfAngle = 60f, DamageKept = 0.3f, MoveScale = 0.5f;

        public static bool InFront(Vector3 position, Vector3 forward, Vector3 source)
        {
            Vector3 to = source - position;
            to.y = 0f;
            forward.y = 0f;
            if (to.sqrMagnitude < 1e-4f || forward.sqrMagnitude < 1e-6f) return true; // on top of the player
            return Vector3.Angle(forward, to) <= HalfAngle;
        }

        public static bool Blockable(DamageInfo info) => !info.FromArea && !info.IsBackstab;
    }
}
