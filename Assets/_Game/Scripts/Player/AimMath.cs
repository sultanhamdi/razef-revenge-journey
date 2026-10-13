using UnityEngine;

namespace Razef.Player
{
    public static class AimMath
    {
        /// <summary>Where the mouse ray meets the horizontal plane at <paramref name="groundY"/>. False when the ray is
        /// parallel to it or points away, so callers keep their previous aim point.</summary>
        public static bool TryGetAimPoint(Ray ray, float groundY, out Vector3 point)
        {
            point = default;
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float t = (groundY - ray.origin.y) / ray.direction.y;
            if (!(t > 0f) || float.IsInfinity(t)) return false; // also rejects NaN
            var p = ray.origin + ray.direction * t;
            if (!IsFinite(p)) return false;
            point = p;
            return true;
        }

        static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }
}
