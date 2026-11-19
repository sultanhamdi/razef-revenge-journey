using UnityEditor;
using UnityEngine;

namespace Razef.Editor
{
    /// <summary>How fast an in-place locomotion clip's feet carry a body: while a foot is planted it slides back under the
    /// body at the speed the body moves. <see cref="CharacterBuilder"/> times the player's run clips with it, so the feet
    /// keep up with the CharacterController instead of sliding.</summary>
    public static class FootSpeed
    {
        /// <summary>A foot counts as planted while it is within this height of its lowest point (m).</summary>
        public const float Contact = 0.03f;

        public struct Gait
        {
            /// <summary>Velocity the clip carries the body at, in the root's space (m/s at playback speed 1).</summary>
            public Vector3 Velocity;
            /// <summary>Normalized time at the middle of the left foot's longest contact.</summary>
            public float LeftMidStance;
        }

        /// <summary>Samples <paramref name="clip"/> on <paramref name="animator"/>'s model and measures the feet in
        /// <paramref name="root"/>'s space, so the model's scale counts.</summary>
        public static Gait Measure(Animator animator, Transform root, AnimationClip clip, int samples = 240)
        {
            var leftFoot = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var rightFoot = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            var left = new Vector3[samples];
            var right = new Vector3[samples];
            bool alreadyOn = AnimationMode.InAnimationMode();
            if (!alreadyOn) AnimationMode.StartAnimationMode();
            try
            {
                for (int i = 0; i < samples; i++)
                {
                    AnimationMode.BeginSampling();
                    AnimationMode.SampleAnimationClip(animator.gameObject, clip, clip.length * i / samples);
                    AnimationMode.EndSampling();
                    left[i] = root.InverseTransformPoint(leftFoot.position);
                    right[i] = root.InverseTransformPoint(rightFoot.position);
                }
            }
            finally
            {
                if (!alreadyOn) AnimationMode.StopAnimationMode();
            }
            return FromFeet(left, right, clip.length / samples);
        }

        /// <summary>One loop of foot positions sampled every <paramref name="dt"/> seconds → the body's velocity: the
        /// opposite of the planted feet's average velocity over the middle half of each contact (touch-down and lift-off
        /// skid, so they are left out).</summary>
        public static Gait FromFeet(Vector3[] left, Vector3[] right, float dt)
        {
            Vector3 sum = Vector3.zero;
            int count = 0;
            Accumulate(left, dt, ref sum, ref count, out int leftStart, out int leftLength);
            Accumulate(right, dt, ref sum, ref count, out _, out _);
            return new Gait
            {
                Velocity = count > 0 ? -sum / count : Vector3.zero,
                LeftMidStance = leftLength > 0 ? Mathf.Repeat((leftStart + leftLength * 0.5f) / left.Length, 1f) : 0f,
            };
        }

        static void Accumulate(Vector3[] foot, float dt, ref Vector3 sum, ref int count, out int longestStart, out int longestLength)
        {
            int n = foot.Length;
            longestStart = 0;
            longestLength = 0;
            float lowest = float.MaxValue;
            foreach (var p in foot) lowest = Mathf.Min(lowest, p.y);
            bool Planted(int i) => foot[i % n].y <= lowest + Contact;

            // Scan one loop starting after a lifted sample, so a contact that wraps around the clip's end stays whole.
            int lifted = -1;
            for (int i = 0; i < n; i++)
                if (!Planted(i)) { lifted = i; break; }
            if (lifted < 0) return; // never lifts a foot: not a gait

            for (int k = 1; k <= n;)
            {
                int start = lifted + k;
                if (!Planted(start)) { k++; continue; }
                int length = 0;
                while (length < n && Planted(start + length)) length++;
                k += length;
                if (length > longestLength) { longestLength = length; longestStart = start % n; }
                int skip = length / 4;
                for (int j = start + skip; j < start + length - 1 - skip; j++)
                {
                    Vector3 v = (foot[(j + 1) % n] - foot[j % n]) / dt;
                    v.y = 0f;
                    sum += v;
                    count++;
                }
            }
        }
    }
}
