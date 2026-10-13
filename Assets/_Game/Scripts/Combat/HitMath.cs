using UnityEngine;

namespace Razef.Combat
{
    /// <summary>Hit shapes for melee attacks, evaluated on the XZ plane.</summary>
    public static class HitMath
    {
        public static bool IsInArc(Vector3 origin, Vector3 forward, Vector3 target, float range, float arcDeg)
        {
            Vector3 to = Flat(target - origin);
            if (to.magnitude > range + 1e-4f) return false;
            if (to.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(Flat(forward), to) <= arcDeg * 0.5f + 1e-3f;
        }

        public static bool IsInPierceLine(Vector3 origin, Vector3 direction, Vector3 target, float length, float width)
        {
            Vector3 dir = Flat(direction).normalized;
            Vector3 to = Flat(target - origin);
            float along = Vector3.Dot(to, dir);
            if (along < 0f || along > length + 1e-4f) return false;
            float sideways = (to - dir * along).magnitude;
            return sideways <= width * 0.5f + 1e-4f;
        }

        static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v;
        }
    }
}
