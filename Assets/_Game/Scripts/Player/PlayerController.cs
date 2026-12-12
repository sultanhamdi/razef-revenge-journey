using Razef.Combat;
using Razef.Core;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>Over-the-shoulder control (spec 2026-11-17 §3.2–3.3): always faces the camera's yaw, WASD moves relative
    /// to the camera, attacks go toward what the centre crosshair points at, Shift dodges with i-frames and Space jumps.
    /// Real gravity since the jump (spec 2026-11-19 §3.3): the player stands on whatever collider is under it.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour, IKnockbackReceiver
    {
        public const float DodgeDistance = 4f;
        public const float DodgeDuration = 0.2f;
        public const float DodgeCooldown = 1f;
        /// <summary>Jump apex above the take-off (m) and gravity (m/s²): about 0.65 s in the air [Asumsi].</summary>
        public const float JumpHeight = 1f, Gravity = 19f;
        /// <summary>The double jump: one more jump in the air, a little lower (m) [Asumsi].</summary>
        public const float AirJumpHeight = 0.8f;
        public const int MaxAirJumps = 1;
        /// <summary>Jump still allowed this long after walking off an edge, and a press this long before landing still counts (s).</summary>
        public const float CoyoteTime = 0.1f, JumpBufferTime = 0.1f;
        /// <summary>Falling this far below the last safe ground puts the player back on it (m).</summary>
        public const float FallOutDepth = 8f;
        /// <summary>Downward speed held on the ground, so the player follows small steps down instead of floating off them.</summary>
        const float GroundStick = 2f;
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
        Vector3 lungeVelocity;
        float lungeTimeLeft;
        float verticalSpeed;
        float sinceGrounded, sinceJumpPressed = float.PositiveInfinity;
        bool jumpedSinceGrounded, airDashUsed, airDashing, dodgeHop;
        int airJumpsUsed;
        Vector3 safePosition;
        bool debugJump;

        public float MoveSpeed { get; set; } = PlayerBase.MoveSpeed;
        /// <summary>Multiplies <see cref="MoveSpeed"/>: 0.5 while blocking (spec 2026-12-11 §2).</summary>
        public float MoveScale { get; set; } = 1f;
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
        /// <summary>Raised on take-off, on landing, and when a fall out of the level put the player back on safe ground.</summary>
        public event System.Action Jumped, Landed, FellOut;
        /// <summary>The last move touched the ground. Traps and footsteps read it: a player in the air is over them.</summary>
        public bool IsGrounded { get; private set; } = true;
        public bool IsAirborne => !IsGrounded;
        /// <summary>Seconds since the player last stood on the ground (0 while on it).</summary>
        public float AirTime => IsGrounded ? 0f : sinceGrounded;
        /// <summary>Upward speed (m/s), negative when falling.</summary>
        public float VerticalSpeed => verticalSpeed;
        /// <summary>In the air only because of the ground dodge's small hop (not a jump or a fall): no jump pose, no landing step.</summary>
        public bool InDodgeHop => dodgeHop && !IsGrounded && AirTime <= DodgeDuration + DodgeHopGrace;
        const float DodgeHopGrace = 0.05f;
        public Camera AimCamera { get; set; }

        Vector2? debugMove;

        /// <summary>Holds a WASD move input (scripted Play-mode checks; input can't be faked there). Null releases it.</summary>
        public void DebugHoldMove(Vector2? move) => debugMove = move;

        /// <summary>Presses Jump once (scripted Play-mode checks).</summary>
        public void DebugJump() => debugJump = true;

        void Awake()
        {
            controller = GetComponent<CharacterController>();
            input = GetComponent<PlayerInputReader>();
            health = GetComponent<Health>();
            safePosition = transform.position;
            AimPoint = transform.position + transform.forward;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            DodgeCooldownRemaining = Mathf.Max(0f, DodgeCooldownRemaining - dt);
            UpdateAim();
            sinceGrounded = IsGrounded ? 0f : sinceGrounded + dt;
            if (IsGrounded)
            {
                jumpedSinceGrounded = false;
                airJumpsUsed = 0;
                airDashUsed = false;
            }
            bool jumpPressed = debugJump || (input != null && input.JumpPressed);
            debugJump = false;
            sinceJumpPressed = jumpPressed ? 0f : sinceJumpPressed + dt;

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
                Velocity = direction * (MoveSpeed * MoveScale);
                motion = Velocity * dt;
                if (JumpMath.ShouldDodge(input != null && input.DodgePressed, IsGrounded, DodgeCooldownRemaining, airDashUsed))
                {
                    StartDodge(direction.sqrMagnitude > 0.01f ? direction : Forward);
                }
                else
                {
                    var jump = JumpMath.NextJump(sinceGrounded, jumpedSinceGrounded, airJumpsUsed, sinceJumpPressed, false);
                    if (jump != JumpKind.None)
                    {
                        verticalSpeed = JumpMath.TakeOffSpeed(jump == JumpKind.Ground ? JumpHeight : AirJumpHeight, Gravity);
                        if (jump == JumpKind.Air) airJumpsUsed++;
                        jumpedSinceGrounded = true;
                        sinceJumpPressed = float.PositiveInfinity; // one jump per press
                        Jumped?.Invoke();
                    }
                }
            }

            if (knockbackTimeLeft > 0f)
            {
                float push = Mathf.Min(dt, knockbackTimeLeft);
                knockbackTimeLeft -= push;
                motion += knockbackVelocity * push;
            }
            if (lungeTimeLeft > 0f)
            {
                float push = Mathf.Min(dt, lungeTimeLeft);
                lungeTimeLeft -= push;
                motion += lungeVelocity * push;
            }

            if (airDashing)
            {
                verticalSpeed = 0f; // the air dash holds its height
                motion.y = 0f;
            }
            else if (IsGrounded && verticalSpeed <= 0f)
            {
                verticalSpeed = -GroundStick;
                motion.y = JumpMath.GroundStickStep(GroundStick, dt);
            }
            else
            {
                motion.y = verticalSpeed * dt - 0.5f * Gravity * dt * dt; // exact parabola per frame: the apex lands on JumpHeight
                verticalSpeed -= Gravity * dt;
            }

            var flags = controller.Move(motion);
            bool wasGrounded = IsGrounded;
            IsGrounded = (flags & CollisionFlags.Below) != 0;
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f) verticalSpeed = 0f; // head hit a ceiling
            if (IsGrounded && !wasGrounded)
            {
                // Not for a one-frame step off a floor seam, nor for the ground dodge's hop (the dash already has its sound).
                bool hop = dodgeHop && sinceGrounded <= DodgeDuration + DodgeHopGrace;
                if (sinceGrounded >= CoyoteTime && !hop) Landed?.Invoke();
                dodgeHop = false;
            }
            if (IsGrounded && !IsDodging) safePosition = transform.position;
            else if (transform.position.y < safePosition.y - FallOutDepth)
            {
                Teleport(safePosition, transform.rotation);
                FellOut?.Invoke();
            }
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

        /// <summary>Carries the player forward with the spear's lunge (spec 2026-12-12 ciri khas §3); unlike a dodge it can
        /// still be hit. A dodge ends it.</summary>
        public void Lunge(Vector3 direction, float distance, float duration)
        {
            direction.y = 0f;
            if (duration <= 0f || direction.sqrMagnitude < 1e-6f) return;
            lungeVelocity = direction.normalized * (distance / duration);
            lungeTimeLeft = duration;
        }

        /// <summary>Puts the player on the floor under it at once (dying or winning mid-jump: the end screen stops scaled
        /// time, which would leave the body hanging in the air while the death animation plays).</summary>
        public void SnapToGround()
        {
            var from = transform.position + Vector3.up * 0.5f;
            if (!Physics.Raycast(from, Vector3.down, out var hit, 60f, GroundMask, QueryTriggerInteraction.Ignore)) return;
            controller.enabled = false;
            transform.position = new Vector3(transform.position.x, hit.point.y + controller.skinWidth, transform.position.z); // standing height
            controller.enabled = true;
            verticalSpeed = 0f;
            IsGrounded = true;
            dodgeHop = false;
        }

        static int GroundMask => ~Layers.Mask(Layers.Player, Layers.Enemy, Layers.Projectile);

        /// <summary>Starts a dodge in <paramref name="direction"/>; public for scripted checks.</summary>
        public void DebugDodge(Vector3 direction) => StartDodge(direction);

        public void Teleport(Vector3 position, Quaternion rotation)
        {
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = true;
            verticalSpeed = 0f;
            IsGrounded = true;
            sinceGrounded = 0f;
            sinceJumpPressed = float.PositiveInfinity;
            jumpedSinceGrounded = airDashUsed = false;
            airJumpsUsed = 0;
            safePosition = position;
            AimPoint = position + rotation * Vector3.forward;
            lungeTimeLeft = 0f;
            if (IsDodging) EndDodge();
        }

        void StartDodge(Vector3 direction)
        {
            direction.y = 0f;
            dodgeDirection = direction.sqrMagnitude > 1e-6f ? direction.normalized : Forward;
            dodgeTimeLeft = DodgeDuration;
            lungeTimeLeft = 0f;
            DodgeCooldownRemaining = DodgeCooldown;
            airDashing = !IsGrounded;
            dodgeHop = !airDashing;
            if (airDashing)
            {
                airDashUsed = true;
                verticalSpeed = 0f;
            }
            else verticalSpeed = JumpMath.DodgeHopSpeed(Gravity, DodgeDuration); // small hop: the feet leave the floor, no sliding
            if (health != null) health.Invulnerable = true;
            Dodged?.Invoke();
        }

        void EndDodge()
        {
            dodgeTimeLeft = 0f;
            airDashing = false;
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
