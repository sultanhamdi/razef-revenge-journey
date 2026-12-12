using UnityEngine;

namespace Razef.Core
{
    /// <summary>Pure math for the over-the-shoulder camera (spec 2026-11-17 §3): camera-relative movement, the
    /// crosshair's attack direction, pitch limits, how far the camera may sit before a wall, and the sensitivity slider.</summary>
    public static class CameraMath
    {
        /// <summary>World XZ direction for a move input, W = where the camera looks. Never longer than 1.</summary>
        public static Vector3 CameraRelativeMove(Vector2 input, float cameraYaw) =>
            Vector3.ClampMagnitude(Quaternion.Euler(0f, cameraYaw, 0f) * new Vector3(input.x, 0f, input.y), 1f);

        /// <summary>Flat direction from the player to what the crosshair points at. Falls back to the camera's flat
        /// forward when the aim point is closer than <paramref name="minDistance"/> (looking at the floor by the feet) or
        /// not a finite point.</summary>
        public static Vector3 AttackDirection(Vector3 playerPos, Vector3 aimPoint, float cameraYaw, float minDistance = 1.5f)
        {
            Vector3 to = aimPoint - playerPos;
            to.y = 0f;
            if (IsFinite(to) && to.magnitude >= minDistance) return to.normalized;
            return Quaternion.Euler(0f, cameraYaw, 0f) * Vector3.forward;
        }

        /// <summary>The crosshair ray moved forward to the player's depth along the view, so a prop or enemy between the
        /// camera and the player can't catch it (an attack toward that would fly backward). Unchanged when the camera is
        /// already past the player.</summary>
        public static Ray AimRayFrom(Ray cameraRay, Vector3 playerPoint)
        {
            float skip = Vector3.Dot(playerPoint - cameraRay.origin, cameraRay.direction);
            return skip > 0f ? new Ray(cameraRay.origin + cameraRay.direction * skip, cameraRay.direction) : cameraRay;
        }

        /// <summary>3D direction for a ranged shot: from where it leaves the weapon to what the crosshair points at, so it
        /// lands under the crosshair (aiming up or down counts) instead of flying parallel to the body. Falls back to the
        /// camera's forward when that point is closer than <paramref name="minDistance"/>, behind the weapon along the
        /// view (looking at the floor by the feet), or not finite.</summary>
        public static Vector3 ShotDirection(Vector3 spawn, Vector3 aimPoint, Vector3 cameraForward, float minDistance = 1f)
        {
            Vector3 forward = cameraForward.sqrMagnitude > 1e-6f ? cameraForward.normalized : Vector3.forward;
            Vector3 to = aimPoint - spawn;
            if (!IsFinite(to) || to.magnitude < minDistance) return forward;
            Vector3 flatTo = new Vector3(to.x, 0f, to.z), flatForward = new Vector3(forward.x, 0f, forward.z);
            if (Vector3.Dot(flatTo, flatForward) <= 0f) return forward;
            return to.normalized;
        }

        public static float ClampPitch(float pitch, float min, float max) => Mathf.Clamp(pitch, min, max);

        /// <summary>Aim-mode blend: moves <paramref name="current"/> toward <paramref name="target"/> (0 or 1) at a constant
        /// rate, all the way in <paramref name="time"/> seconds; zero time snaps.</summary>
        public static float MoveBlend(float current, float target, float dt, float time) =>
            time <= 0f ? target : Mathf.MoveTowards(current, target, dt / time);

        /// <summary>How far behind the pivot the camera may sit: desired distance, or short of a wall hit by the padding.</summary>
        public static float AllowedDistance(float desired, float hitDistance, bool hit, float padding = 0.2f) =>
            hit ? Mathf.Max(0f, Mathf.Min(desired, hitDistance - padding)) : desired;

        /// <summary>Glides in toward a wall at <paramref name="pullSpeed"/> m/s and eases back out over about
        /// <paramref name="recoverTime"/>, never past <paramref name="allowed"/>. The pull is faster than the player can
        /// move, so backing into a wall follows it exactly; only a sudden block (a corner, a pillar) is spread over frames.</summary>
        public static float NextDistance(float current, float allowed, float dt, float recoverTime, float pullSpeed)
        {
            if (allowed <= current) return Mathf.MoveTowards(current, allowed, pullSpeed * dt);
            float t = recoverTime > 0f ? 1f - Mathf.Exp(-dt / recoverTime) : 1f;
            return Mathf.Min(allowed, current + (allowed - current) * t);
        }

        /// <summary>Settings slider 0..1 → look speed multiplier: 0 → 0.25×, 0.5 → 1×, 1 → 2× (linear on each half).</summary>
        public static float SensitivityMultiplier(float slider01)
        {
            float s = Mathf.Clamp01(slider01);
            return s <= 0.5f ? Mathf.Lerp(0.25f, 1f, s / 0.5f) : Mathf.Lerp(1f, 2f, (s - 0.5f) / 0.5f);
        }

        static bool IsFinite(Vector3 v) =>
            !float.IsNaN(v.x) && !float.IsNaN(v.y) && !float.IsNaN(v.z) &&
            !float.IsInfinity(v.x) && !float.IsInfinity(v.y) && !float.IsInfinity(v.z);
    }
}
