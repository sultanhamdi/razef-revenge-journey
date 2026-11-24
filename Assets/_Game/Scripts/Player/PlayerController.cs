using Razef.Combat;
using Razef.Core;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>Over-the-shoulder control (spec 2026-11-17 §3.2–3.3): always faces the camera's yaw, WASD moves relative
    /// to the camera, attacks go toward what the centre crosshair points at, and Space dodges with i-frames.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, IKnockbackReceiver
    {
        public const float DodgeDistance = 4f;
        public const float DodgeDuration = 0.2f;
        public const float DodgeCooldown = 1f;
        const float KnockbackDuration = 0.25f;
        const float KnockbackDistancePerForce = 0.25f;
        /// <summary>How far the crosshair ray looks for something to aim at.</summary>
        public const float AimRange = 100f;
        /// <summary>Height on the player where the crosshair ray starts looking (about the camera pivot).</summary>
        const float AimPlayerHeight = 1.6f;

        CharacterController controller;
        PlayerInputReader input;
        Health health;
        Vector3 dodgeDirection;
        float dodgeTimeLeft;
        Vector3 knockbackVelocity;
        float knockbackTimeLeft;
        float groundY;

        public float MoveSpeed { get; set; } = PlayerBase.MoveSpeed;
        public Vector3 Velocity { get; private set; }
        /// <summary>What the centre crosshair points at (first collider hit, or the ray's end).</summary>
        public Vector3 AimPoint { get; private set; }
        /// <summary>Flat attack direction toward <see cref="AimPoint"/>, or the camera's flat forward when it is too
        /// close (<see cref="CameraMath.AttackDirection"/>).</summary>
        public Vector3 AimDirection => CameraMath.AttackDirection(transform.position, AimPoint, ViewYaw);
        /// <summary>The camera's 3D forward (the crosshair ray), or the body's forward without a camera.</summary>
        public Vector3 AimForward => View != null ? View.transform.forward : transform.forward;
        public Vector3 Forward => transform.forward;
        public bool IsDodging => dodgeTimeLeft > 0f;
        public float DodgeCooldownRemaining { get; private set; }
        public event System.Action Dodged;
        public Camera AimCamera { get; set; }

        Vector2? debugMove;

        /// <summary>Holds a WASD move input (scripted Play-mode checks; input can't be faked there). Null releases it.</summary>
        public void DebugHoldMove(Vector2? move) => debugMove = move;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            groundY = transform.position.y;
            AimPoint = transform.position + transform.forward;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            DodgeCooldownRemaining = Mathf.Max(0f, DodgeCooldownRemaining - dt);
            UpdateAim();

            Vector3 motion;
            if (IsDodging)
            {
                float step = Mathf.Min(dt, dodgeTimeLeft);
                Velocity = dodgeDirection * (DodgeDistance / DodgeDuration);
                motion = Velocity * step;
                dodgeTimeLeft -= step;
                if (dodgeTimeLeft <= 0f) EndDodge();
            }
            else
            {
                Vector2 m = debugMove ?? (input != null ? input.Move : Vector2.zero);
                Vector3 direction = CameraMath.CameraRelativeMove(m, ViewYaw);
                Velocity = direction * MoveSpeed;
                motion = Velocity * dt;
                if (input != null && input.DodgePressed && DodgeCooldownRemaining <= 0f)
                    StartDodge(direction.sqrMagnitude > 0.01f ? direction : Forward);
            }

            if (knockbackTimeLeft > 0f)
            {
                float push = Mathf.Min(dt, knockbackTimeLeft);
                knockbackTimeLeft -= push;
                motion += knockbackVelocity * push;
            }

            motion.y = groundY - transform.position.y;
            controller.Move(motion);
            FaceView();
        }

        /// <summary>Pushed by a strike (the dragon's wing gust): the same force scale as enemy knockback.</summary>
        public void ApplyKnockback(Vector3 direction, float force)
        {
            direction.y = 0f;
            if (force <= 0f || direction.sqrMagnitude < 1e-6f) return;
            knockbackVelocity = direction.normalized * (force * KnockbackDistancePerForce / KnockbackDuration);
            knockbackTimeLeft = KnockbackDuration;
        }

        /// <summary>Starts a dodge in <paramref name="direction"/>; public for scripted checks.</summary>
        public void DebugDodge(Vector3 direction) => StartDodge(direction);

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            groundY = position.y;
            AimPoint = position + rotation * Vector3.forward;
            if (IsDodging) EndDodge();
        }

        void StartDodge(Vector3 direction)
        {
            direction.y = 0f;
            dodgeDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : Forward;
            dodgeTimeLeft = DodgeDuration;
            DodgeCooldownRemaining = DodgeCooldown;
            if (health != null) health.Invulnerable = true;
            Dodged?.Invoke();
        }

        void EndDodge()
        {
            dodgeTimeLeft = 0f;
            if (health != null) health.Invulnerable = false;
        }

        Camera View => AimCamera != null ? AimCamera : Camera.main;

        /// <summary>The camera's yaw; without a camera, the current facing (so nothing turns).</summary>
        float ViewYaw => View != null ? View.transform.eulerAngles.y : transform.eulerAngles.y;

        static int AimMask => ~Layers.Mask(Layers.Player, Layers.Projectile, 2);

        void UpdateAim()
        {
            var cam = View;
            if (cam == null) return;
            var ray = CameraMath.AimRayFrom(cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f)), transform.position + Vector3.up * AimPlayerHeight);
            AimPoint = Physics.Raycast(ray, out var hit, AimRange, AimMask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : ray.origin + ray.direction * AimRange;
        }

        void FaceView()
        {
            if (View != null) transform.rotation = Quaternion.Euler(0f, ViewYaw, 0f);
        }

        void OnDisable()
        {
            if (IsDodging) EndDodge();
        }
    }
}
