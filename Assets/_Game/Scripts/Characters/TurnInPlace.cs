using Razef.Combat;
using Razef.Player;
using UnityEngine;

namespace Razef.Characters
{
    /// <summary>Lag of the player's model behind its camera-facing root (spec 2026-12-01 §3.2).</summary>
    public struct TurnState
    {
        /// <summary>Model yaw minus root yaw (degrees).</summary>
        public float Offset;
        /// <summary>Catching up with a side-step.</summary>
        public bool Turning;
    }

    /// <summary>Turn-in-place, visual only (spec 2026-12-01 §3.2): the root keeps facing the camera (aim, strafe and
    /// attacks don't change), but while the player stands still the model keeps its own yaw, so turning the camera
    /// doesn't spin the feet on the floor. Past 60° the feet side-step to catch up. <see cref="AimLook"/> twists the chest
    /// back toward the crosshair by the hips' turn, so the upper body follows the camera at once. Sits on the model, after
    /// <see cref="CharacterAnimator"/> so its side-step overrides the locomotion blend.</summary>
    [DefaultExecutionOrder(50)]
    [RequireComponent(typeof(Animator))]
    public class TurnInPlace : MonoBehaviour
    {
        public const float StartAngle = 60f, StopAngle = 5f, TurnSpeed = 300f, ReturnSpeed = 720f, MaxOffset = 120f;
        /// <summary>Standing still means slower than this (m/s), on the ground and not dodging.</summary>
        public const float IdleSpeed = 0.5f;
        /// <summary>Side-step blend while catching up: MoveX ±0.6 at MoveRate 0.6.</summary>
        public const float SideStep = 0.6f, StepRate = 0.6f;
        /// <summary>A root jump farther than this in one frame is a teleport (door, fall-out): start fresh.</summary>
        const float TeleportDistance = 2f;

        Animator animator;
        Transform root;
        PlayerController player;
        CharacterController body;
        Health health;
        TurnState state;
        float lastRootYaw;
        Vector3 lastRootPosition;
        bool started;

        public float Offset => state.Offset;
        public bool Turning => state.Turning;

        /// <summary>One frame: <paramref name="rootYawDelta"/> is how far the root turned. Idle: the model holds its world
        /// yaw, catches up past <see cref="StartAngle"/> at <see cref="TurnSpeed"/> until within <see cref="StopAngle"/>,
        /// never lags more than <see cref="MaxOffset"/>. Not idle: back to the root at <see cref="ReturnSpeed"/>.</summary>
        public static TurnState Step(TurnState s, float rootYawDelta, bool idle, float dt)
        {
            float offset = Mathf.Clamp(s.Offset - rootYawDelta, -MaxOffset, MaxOffset);
            if (!idle) return new TurnState { Offset = Mathf.MoveTowards(offset, 0f, ReturnSpeed * dt), Turning = false };
            bool turning = s.Turning || Mathf.Abs(offset) > StartAngle;
            if (turning)
            {
                offset = Mathf.MoveTowards(offset, 0f, TurnSpeed * dt);
                if (Mathf.Abs(offset) < StopAngle) turning = false;
            }
            return new TurnState { Offset = offset, Turning = turning };
        }

        void Awake()
        {
            animator = GetComponent<Animator>();
            root = transform.parent;
            if (root == null) return;
            player = root.GetComponent<PlayerController>();
            body = root.GetComponent<CharacterController>();
            health = root.GetComponent<Health>();
        }

        void Update()
        {
            if (player == null || Time.deltaTime <= 0f) return;
            if (health != null && health.IsDead) return; // freeze where it is: the death animation plays from this pose
            float yaw = root.eulerAngles.y;
            bool teleported = (root.position - lastRootPosition).sqrMagnitude > TeleportDistance * TeleportDistance;
            if (!started || teleported)
            {
                state = default;
                started = true;
            }
            else
            {
                Vector3 v = body != null ? body.velocity : player.Velocity;
                v.y = 0f;
                bool idle = v.magnitude < IdleSpeed && player.IsGrounded && !player.IsDodging;
                state = Step(state, Mathf.DeltaAngle(lastRootYaw, yaw), idle, Time.deltaTime);
            }
            lastRootYaw = yaw;
            lastRootPosition = root.position;
            transform.localRotation = Quaternion.Euler(0f, state.Offset, 0f);
            if (state.Turning)
            {
                animator.SetFloat(CharacterAnimator.MoveXId, -Mathf.Sign(state.Offset) * SideStep);
                animator.SetFloat(CharacterAnimator.MoveZId, 0f);
                animator.SetFloat(CharacterAnimator.MoveRateId, StepRate);
            }
        }
    }
}
