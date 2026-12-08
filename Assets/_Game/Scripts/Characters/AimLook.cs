using Razef.Combat;
using Razef.Core;
using Razef.Player;
using UnityEngine;

namespace Razef.Characters
{
    /// <summary>Keeps the player's chest facing where the camera looks, Skyrim style. The side and diagonal runs turn the
    /// hips up to ~70° toward the run (and the upper-body attacks ride on them), so after the Animator has posed the bones
    /// this twists the spine back by the hips' turn: the chest, and the bow, face the crosshair while the legs run any
    /// direction. Only the hips' turn is undone, so a swing keeps its own torso motion. It also leans the torso a little
    /// with the camera's pitch. (Humanoid look-at IK can't twist the spine past ~40°.) Sits on the model.</summary>
    [RequireComponent(typeof(Animator))]
    public class AimLook : MonoBehaviour
    {
        [Tooltip("How much of the hips' turn the spine undoes (1 = the chest faces the camera).")]
        [Range(0f, 1f)] public float twistWeight = 1f;
        [Tooltip("Largest twist (degrees), so a twist never wrings the spine around.")]
        public float maxTwist = 80f;
        [Tooltip("How much of the camera's pitch the torso leans with.")]
        [Range(0f, 1f)] public float leanWeight = 0.35f;
        [Tooltip("Largest lean (degrees).")]
        public float maxLean = 20f;
        [Tooltip("Smoothing of the hips' turn (s). Short: a longer one lags the clip's hip turns (the catch-up side-step, the run's pelvis swing) and swings the chest off the crosshair (0.12 s: up to 30°; 0.03 s: 11°).")]
        public float hipSmoothTime = 0.03f;
        [Tooltip("Seconds to ease the whole effect in or out (dying lets go).")]
        public float blendTime = 0.2f;

        Animator animator;
        PlayerController player;
        Health health;
        TurnInPlace turn;
        Transform leftThigh, rightThigh;
        Transform[] spine, leanBones;
        float hipYaw, hipVelocity, weight;
        bool posed;
        Quaternion lastWritten;

        /// <summary>Current effect weight, 0..1 (scripted checks).</summary>
        public float Weight => weight;
        /// <summary>Last twist applied to the spine, degrees (scripted checks).</summary>
        public float Twist { get; private set; }

        void Awake()
        {
            animator = GetComponent<Animator>();
            player = GetComponentInParent<PlayerController>();
            health = GetComponentInParent<Health>();
            turn = GetComponent<TurnInPlace>();
            leftThigh = animator.GetBoneTransform(HumanBodyBones.LeftUpperLeg);
            rightThigh = animator.GetBoneTransform(HumanBodyBones.RightUpperLeg);
            spine = Bones(HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest);
            leanBones = Bones(HumanBodyBones.Spine, HumanBodyBones.Chest, HumanBodyBones.UpperChest, HumanBodyBones.Neck);
        }

        Transform[] Bones(params HumanBodyBones[] ids) =>
            System.Array.FindAll(System.Array.ConvertAll(ids, animator.GetBoneTransform), b => b != null);

        void LateUpdate()
        {
            if (player == null || spine.Length == 0 || leftThigh == null || rightThigh == null) return;
            // The Animator poses the bones before LateUpdate. When it didn't this frame (nothing to evaluate), last
            // frame's twist is still on them: adding it again would wind the spine up.
            if (posed && spine[0].localRotation == lastWritten) return;

            float dt = Time.deltaTime;
            bool alive = health == null || !health.IsDead;
            weight = CameraMath.MoveBlend(weight, alive ? 1f : 0f, dt, blendTime);
            Transform root = player.transform;
            // Only the clip's own hip sway is smoothed (measured against the model); the model's lag behind the root
            // (TurnInPlace) is added as is, so the chest stays on the crosshair while the camera turns.
            float sway = HipYaw(leftThigh.position, rightThigh.position, transform.forward);
            hipYaw = posed ? Mathf.SmoothDampAngle(hipYaw, sway, ref hipVelocity, hipSmoothTime, Mathf.Infinity, Mathf.Max(dt, 1e-4f)) : sway;
            float modelLag = turn != null ? turn.Offset : 0f;

            Twist = TwistFor(hipYaw + modelLag, twistWeight, maxTwist) * weight;
            float lean = LeanFor(player.AimForward, leanWeight, maxLean) * weight;
            var twistStep = Quaternion.AngleAxis(Twist / spine.Length, Vector3.up);
            foreach (var bone in spine) bone.rotation = twistStep * bone.rotation;
            var leanStep = Quaternion.AngleAxis(lean / leanBones.Length, root.right);
            foreach (var bone in leanBones) bone.rotation = leanStep * bone.rotation;

            lastWritten = spine[0].localRotation;
            posed = true;
        }

        /// <summary>Another pose script (ArmPose) turned the spine after this one: remember the result, so a frame the
        /// Animator doesn't pose again is still recognised and the twist isn't added twice.</summary>
        public void SpineChanged()
        {
            if (posed && spine.Length > 0) lastWritten = spine[0].localRotation;
        }

        /// <summary>How far the hips face away from <paramref name="forward"/> around the vertical (degrees, + = right),
        /// from the line between the thighs.</summary>
        public static float HipYaw(Vector3 leftThigh, Vector3 rightThigh, Vector3 forward)
        {
            Vector3 across = rightThigh - leftThigh;
            across.y = 0f;
            forward.y = 0f;
            if (across.sqrMagnitude < 1e-8f || forward.sqrMagnitude < 1e-8f) return 0f;
            return Vector3.SignedAngle(forward, Vector3.Cross(across, Vector3.up), Vector3.up);
        }

        /// <summary>Spine twist that undoes <paramref name="weight"/> of the hips' turn, within ±<paramref name="max"/>.</summary>
        public static float TwistFor(float hipYaw, float weight, float max) => Mathf.Clamp(-hipYaw * weight, -max, max);

        /// <summary>Torso lean with the camera: positive (forward) when looking down, within ±<paramref name="max"/>.</summary>
        public static float LeanFor(Vector3 aimForward, float weight, float max)
        {
            if (aimForward.sqrMagnitude < 1e-8f) return 0f;
            float pitch = -Mathf.Asin(Mathf.Clamp(aimForward.normalized.y, -1f, 1f)) * Mathf.Rad2Deg;
            return Mathf.Clamp(pitch * weight, -max, max);
        }
    }
}
