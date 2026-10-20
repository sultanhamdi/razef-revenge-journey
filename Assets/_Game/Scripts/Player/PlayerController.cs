using Razef.Combat;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>WASD movement (world-relative, W = +Z), mouse aim and Space dodge with i-frames (design doc §1).</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, IKnockbackReceiver
    {
        public const float DodgeDistance = 4f;
        public const float DodgeDuration = 0.2f;
        public const float DodgeCooldown = 1f;
        const float KnockbackDuration = 0.25f;
        const float KnockbackDistancePerForce = 0.25f;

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
        public Vector3 AimPoint { get; private set; }
        public Vector3 Forward => transform.forward;
        public bool IsDodging => dodgeTimeLeft > 0f;
        public float DodgeCooldownRemaining { get; private set; }
        public event System.Action Dodged;
        public Camera AimCamera { get; set; }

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
                Vector2 m = input != null ? input.Move : Vector2.zero;
                Vector3 direction = Vector3.ClampMagnitude(new Vector3(m.x, 0f, m.y), 1f);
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
            FaceAimPoint();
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

        void UpdateAim()
        {
            var cam = AimCamera != null ? AimCamera : Camera.main;
            if (cam == null || input == null) return;
            if (AimMath.TryGetAimPoint(cam.ScreenPointToRay(input.AimScreen), groundY, out var point))
                AimPoint = point;
        }

        void FaceAimPoint()
        {
            Vector3 look = AimPoint - transform.position;
            look.y = 0f;
            if (look.sqrMagnitude > 0.01f) transform.rotation = Quaternion.LookRotation(look);
        }

        void OnDisable()
        {
            if (IsDodging) EndDodge();
        }
    }
}
