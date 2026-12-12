using UnityEngine;

namespace Razef.Characters
{
    /// <summary>Analytic two-bone IK (spec 2026-12-08 pose busur §2.1): places the hand of an upper/lower arm chain on a
    /// target, the elbow bending toward a hint point. Bone lengths never change; a target out of reach straightens the
    /// arm toward it. Weight blends from the animated pose (0) to the solution (1).</summary>
    public static class TwoBoneIK
    {
        public static void Solve(Transform upper, Transform lower, Transform end, Vector3 target, Vector3 hint, float weight)
        {
            if (upper == null || lower == null || end == null || weight <= 0f) return;
            weight = Mathf.Min(weight, 1f);
            Vector3 a = upper.position, b = lower.position, c = end.position;
            float lab = Vector3.Distance(a, b), lcb = Vector3.Distance(b, c);
            if (lab < 1e-5f || lcb < 1e-5f) return;

            Vector3 toTarget = target - a;
            if (toTarget.sqrMagnitude < 1e-10f) return;
            Vector3 dir = toTarget.normalized;
            float lat = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(lab - lcb) + 1e-4f, lab + lcb - 1e-4f);

            // The bend direction: the hint, else the current elbow, else any perpendicular, off the shoulder-hand line.
            Vector3 bend = Vector3.ProjectOnPlane(hint - a, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(b - a, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(Vector3.up, dir);
            if (bend.sqrMagnitude < 1e-8f) bend = Vector3.ProjectOnPlane(Vector3.forward, dir);
            bend.Normalize();

            float cosA = Mathf.Clamp((lab * lab + lat * lat - lcb * lcb) / (2f * lab * lat), -1f, 1f);
            float sinA = Mathf.Sqrt(1f - cosA * cosA);
            Vector3 elbow = a + dir * (cosA * lab) + bend * (sinA * lab);
            Vector3 hand = a + dir * lat;

            Quaternion upper0 = upper.rotation, lower0 = lower.rotation;
            upper.rotation = Quaternion.FromToRotation(b - a, elbow - a) * upper0;
            Quaternion upperSolved = upper.rotation;
            lower.rotation = Quaternion.FromToRotation(end.position - lower.position, hand - lower.position) * lower.rotation;
            Quaternion lowerSolved = lower.rotation;
            if (weight >= 1f) return;
            upper.rotation = Quaternion.Slerp(upper0, upperSolved, weight);
            lower.rotation = Quaternion.Slerp(lower0, lowerSolved, weight);
        }
    }

    /// <summary>The sideways sword slash's timeline (spec 2026-12-08 pose busur §2.3). Angles are degrees round the
    /// vertical from the aim direction, + = right. The hand winds back to the right, sweeps across the front so the blade
    /// is straight ahead when the hit lands (the end of the windup), follows through to the left at the same speed, then
    /// hands back to the attack clip.</summary>
    public static class SwordSlash
    {
        public const float WindAngle = 100f, EndAngle = -80f, WindFraction = 0.4f, Recover = 0.2f;
        /// <summary>The spine turns with the hand by this fraction of its angle.</summary>
        public const float BodyTwist = 0.3f;
        /// <summary>Radius of the hand's arc, as a fraction of the arm's length.</summary>
        public const float Reach = 0.8f;
        const float MinWindup = 0.05f;

        static float Speed(float windup) => WindAngle / (Mathf.Max(windup, MinWindup) * (1f - WindFraction));

        /// <summary>Seconds from the click to the end of the follow-through.</summary>
        public static float End(float windup) => Mathf.Max(windup, MinWindup) + -EndAngle / Speed(windup);

        public static float Angle(float elapsed, float windup)
        {
            float w = Mathf.Max(windup, MinWindup);
            float start = w * WindFraction;
            if (elapsed <= start) return WindAngle;
            return Mathf.Max(EndAngle, WindAngle - (elapsed - start) * Speed(windup));
        }

        public static float Weight(float elapsed, float windup)
        {
            if (elapsed < 0f) return 0f;
            float w = Mathf.Max(windup, MinWindup);
            float rampIn = w * WindFraction;
            if (elapsed < rampIn) return elapsed / rampIn;
            float end = End(windup);
            if (elapsed <= end) return 1f;
            return Mathf.Clamp01(1f - (elapsed - end) / Recover);
        }

        public static bool IsDone(float elapsed, float windup) => elapsed > End(windup) + Recover;
    }

    /// <summary>The spear thrust's timeline (fix 2026-12-08): the thrust clip points the blade at the floor, so ArmPose
    /// turns the spear level toward the aim. Weight 0..1: ramps in over the first part of the windup, holds through the
    /// hit (the VFX leaves the tip there) and a moment after, then hands back to the clip.</summary>
    public static class SpearThrust
    {
        public const float RampFraction = 0.5f, Hold = 0.15f, Recover = 0.2f;
        const float MinWindup = 0.05f;

        public static float Weight(float elapsed, float windup)
        {
            if (elapsed < 0f) return 0f;
            float w = Mathf.Max(windup, MinWindup);
            float rampIn = w * RampFraction;
            if (elapsed < rampIn) return elapsed / rampIn;
            if (elapsed <= w + Hold) return 1f;
            return Mathf.Clamp01(1f - (elapsed - w - Hold) / Recover);
        }

        public static bool IsDone(float elapsed, float windup) => elapsed > Mathf.Max(windup, MinWindup) + Hold + Recover;
    }

    /// <summary>How far the bow is raised and its string drawn (spec 2026-12-08 pose busur §2.2), both 0..1. Aiming
    /// raises the bow and draws and holds the string; a click draws it fully by the release; the release snaps the string
    /// straight and, after a moment of slack, aiming draws the next arrow. The bow stays up for a while after a shot.</summary>
    public class BowDraw
    {
        public const float RaiseIn = 0.12f, RaiseOut = 0.25f, HoldAfterShot = 0.6f, DrawTime = 0.25f, Slack = 0.12f;

        float shotTimer = -1f, shotWindup, slack, sinceShot = float.PositiveInfinity;

        public float Raise { get; private set; }
        public float Draw { get; private set; }
        /// <summary>An arrow sits on the string (drawn at all, and not just released).</summary>
        public bool ArrowNocked => Draw > 0.05f;
        public bool Shooting => shotTimer >= 0f;

        public void OnShotStarted(float windup)
        {
            shotTimer = 0f;
            shotWindup = Mathf.Max(windup, 0.01f);
            slack = 0f;
        }

        public void OnReleased()
        {
            shotTimer = -1f;
            Draw = 0f;
            slack = Slack;
            sinceShot = 0f;
        }

        public void OnCancelled()
        {
            shotTimer = -1f;
            Draw = 0f;
            slack = Slack;
        }

        /// <param name="held">The player's draw while holding Attack (spec 2026-12-11 §1): the string follows it.</param>
        public void Tick(float dt, bool aiming, float? held = null)
        {
            sinceShot += dt;
            if (held.HasValue)
            {
                Draw = Mathf.Clamp01(held.Value);
                slack = 0f;
                Raise = Mathf.MoveTowards(Raise, 1f, dt / RaiseIn);
                Raise = Mathf.Max(Raise, Draw);
                return;
            }
            if (shotTimer >= 0f)
            {
                shotTimer += dt;
                Draw = Mathf.Max(Draw, Mathf.Clamp01(shotTimer / shotWindup));
            }
            else if (slack > 0f)
            {
                slack -= dt;
                Draw = 0f;
            }
            else Draw = Mathf.MoveTowards(Draw, aiming ? 1f : 0f, dt / DrawTime);

            float target = aiming || Shooting || sinceShot < HoldAfterShot ? 1f : 0f;
            Raise = Mathf.MoveTowards(Raise, target, dt / (target > Raise ? RaiseIn : RaiseOut));
            if (Shooting) Raise = Mathf.Max(Raise, Draw); // a quick shot from the hip brings the bow up with the draw
        }

        /// <summary>The string's middle point: halfway between the bow tips when slack, at the drawing hand when drawn.</summary>
        public static Vector3 Nock(Vector3 top, Vector3 bottom, Vector3 hand, float draw) =>
            Vector3.Lerp((top + bottom) * 0.5f, hand, Mathf.Clamp01(draw));
    }
}
