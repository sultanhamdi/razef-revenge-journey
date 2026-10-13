using UnityEngine;

namespace Razef.AI
{
    public static class FlankMath
    {
        /// <summary>Point at <paramref name="radius"/> from the player, <paramref name="angleDeg"/> away from the
        /// player's facing toward <paramref name="side"/> (+1 right, -1 left). Works on the XZ plane.</summary>
        public static Vector3 FlankPoint(Vector3 playerPos, Vector3 playerForward, int side, float angleDeg, float radius)
        {
            Vector3 forward = Flat(playerForward);
            Vector3 direction = Quaternion.Euler(0f, Mathf.Sign(side) * angleDeg, 0f) * forward;
            return playerPos + direction * radius;
        }

        /// <summary>True when the enemy sits at least <paramref name="minAngleDeg"/> away from the player's facing.</summary>
        public static bool IsBehind(Vector3 playerPos, Vector3 playerForward, Vector3 enemyPos, float minAngleDeg)
        {
            Vector3 toEnemy = enemyPos - playerPos;
            toEnemy.y = 0f;
            if (toEnemy.sqrMagnitude < 1e-6f) return false;
            return Vector3.Angle(Flat(playerForward), toEnemy) >= minAngleDeg - 1e-3f;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude < 1e-6f ? Vector3.forward : v.normalized;
        }
    }
}
