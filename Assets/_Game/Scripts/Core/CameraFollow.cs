using Razef.Player;
using UnityEngine;

namespace Razef.Core
{
    /// <summary>Over-the-shoulder orbit camera, Skyrim style (spec 2026-11-17 §3.1). <c>Player/Look</c> turns it in
    /// <see cref="Update"/>, before <see cref="PlayerController"/> reads its yaw; <see cref="LateUpdate"/> places it
    /// behind the right shoulder and pulls it in front of any wall between it and the player.</summary>
    [DefaultExecutionOrder(-50)]
    public class CameraFollow : MonoBehaviour
    {
        public const float MouseDegreesPerPixel = 0.1f;
        /// <summary>How fast a wall pulls the camera in and the shoulder toward the player (m/s).</summary>
        const float PullSpeed = 20f, SidePullSpeed = 6f;
        public const float StickYawSpeed = 180f, StickPitchSpeed = 120f;

        /// <summary>Look speed multiplier from Pengaturan (<see cref="CameraMath.SensitivityMultiplier"/>).</summary>
        public static float Sensitivity = 1f;

        public Transform target;
        [Tooltip("Height of the orbit pivot above the player's feet (about shoulder height).")]
        public float pivotHeight = 1.9f;
        [Tooltip("Sideways offset to the right, so the player (and the bow in the right hand) stays left of the crosshair.")]
        public float shoulderOffset = 0.9f;
        [Tooltip("Distance behind the pivot, multiplied by zoom.")]
        public float armLength = 4.5f;
        [Tooltip("Multiplier on armLength, set per level by GameManager (LevelRoot.cameraZoom).")]
        public float zoom = 1f;
        public float minPitch = -35f, maxPitch = 60f, startPitch = 15f;
        [Tooltip("Radius of the sphere cast that keeps the camera in front of walls.")]
        public float collisionRadius = 0.25f;
        [Tooltip("Seconds to ease back out after a wall stops blocking.")]
        public float recoverTime = 0.28f;
        [Tooltip("Seconds the view must stay clear before the camera backs out again, so passing pillars and corners don't pump it.")]
        public float recoverDelay = 0.3f;
        [Tooltip("Smoothing of the pivot following the player.")]
        public float positionSmoothTime = 0.05f;
        [Tooltip("The camera never dips below this height above the player's feet (it ignores the floor collider).")]
        public float minHeight = 0.3f;
        [Tooltip("Off while a menu is open (GameUI follows ModalStack).")]
        public bool lookEnabled = true;

        [Header("Aim mode (hold right click with a ranged weapon)")]
        public float normalFieldOfView = 60f;
        [Tooltip("Field of view while aiming: the zoom.")]
        public float aimFieldOfView = 45f;
        [Tooltip("Distance behind the shoulder while aiming (multiplied by zoom).")]
        public float aimArmLength = 2.2f;
        public float aimShoulderOffset = 1.0f;
        [Tooltip("Seconds to ease fully into or out of aim mode.")]
        public float aimBlendTime = 0.12f;
        [Tooltip("Look speed multiplier while aiming, for finer aim.")]
        public float aimSensitivityScale = 0.7f;

        PlayerInputReader input;
        Razef.Player.PlayerCombat combat;
        Camera view;
        float yaw, pitch, distance, side, clearFor, aimBlend;
        readonly RaycastHit[] castHits = new RaycastHit[16];
        bool debugAim;
        Vector3 pivot, pivotVelocity;
        bool placed;
        float shakeAmplitude, shakeDuration, shakeLeft;

        public float Yaw => yaw;
        public float Pitch => pitch;
        /// <summary>Current shake offset added to the placed camera (scripted checks).</summary>
        public Vector3 ShakeOffset { get; private set; }

        /// <summary>A short random shake of up to <paramref name="amplitude"/> metres that fades linearly over
        /// <paramref name="duration"/> seconds of scaled time (hit feedback, spec 2026-12-01 §3.1). A stronger shake
        /// replaces a weaker one still running.</summary>
        public void Shake(float amplitude, float duration)
        {
            if (amplitude <= 0f || duration <= 0f) return;
            float current = shakeLeft > 0f ? shakeAmplitude * shakeLeft / shakeDuration : 0f;
            if (amplitude < current) return;
            shakeAmplitude = amplitude;
            shakeDuration = shakeLeft = duration;
        }

        /// <summary>0 = normal view, 1 = fully zoomed into aim mode.</summary>
        public float AimBlend => aimBlend;

        /// <summary>Only walls and fixed obstacles push the camera in. Enemies circling the player would throw it around;
        /// <see cref="OcclusionFader"/> hides the ones standing right in front of the lens instead.</summary>
        public static int CollisionMask => Layers.Mask(Layers.Obstacle);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Sensitivity = 1f;

        /// <summary>Faces where the player faces, at the start pitch, and jumps straight behind them.</summary>
        public void SnapToTarget()
        {
            if (target == null) return;
            yaw = target.eulerAngles.y;
            pitch = startPitch;
            aimBlend = 0f;
            pivot = PivotGoal();
            pivotVelocity = Vector3.zero;
            Place(0f, true);
        }

        /// <summary>Cuts the camera to the player at once, keeping its angles (after the fall-out net puts the player back,
        /// instead of swooping up after it).</summary>
        public void SnapPivot()
        {
            if (target == null) return;
            pivot = PivotGoal();
            pivotVelocity = Vector3.zero;
            Place(0f, true);
        }

        /// <summary>Holds aim mode as if right click were held (scripted Play-mode checks; input can't be faked there).</summary>
        public void DebugHoldAim(bool hold) => debugAim = hold;

        /// <summary>Sets the view angles directly (scripted Play-mode checks).</summary>
        public void SetAngles(float newYaw, float newPitch)
        {
            yaw = Mathf.Repeat(newYaw, 360f);
            pitch = CameraMath.ClampPitch(newPitch, minPitch, maxPitch);
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void Update()
        {
            if (target == null) return;
            if (combat == null || combat.transform != target) combat = target.GetComponent<Razef.Player.PlayerCombat>();
            bool aiming = lookEnabled && (debugAim || (combat != null && combat.IsAiming));
            aimBlend = CameraMath.MoveBlend(aimBlend, aiming ? 1f : 0f, Time.unscaledDeltaTime, aimBlendTime);
            if (lookEnabled) ReadLook();
            transform.rotation = Quaternion.Euler(pitch, yaw, 0f);
        }

        void LateUpdate()
        {
            if (target == null) return;
            if (!placed)
            {
                SnapToTarget();
                return;
            }
            float dt = Time.unscaledDeltaTime;
            pivot = Vector3.SmoothDamp(pivot, PivotGoal(), ref pivotVelocity, positionSmoothTime, Mathf.Infinity, dt);
            Place(dt, false);
        }

        void ReadLook()
        {
            if (input == null || input.transform != target) input = target.GetComponent<PlayerInputReader>();
            if (input == null) return;
            Vector2 look = input.Look;
            if (look.sqrMagnitude < 1e-8f) return;
            Vector2 degrees = input.LookIsPointer
                ? look * MouseDegreesPerPixel
                : new Vector2(look.x * StickYawSpeed, look.y * StickPitchSpeed) * Time.unscaledDeltaTime;
            degrees *= Sensitivity * Mathf.Lerp(1f, aimSensitivityScale, aimBlend);
            yaw = Mathf.Repeat(yaw + degrees.x, 360f);
            pitch = CameraMath.ClampPitch(pitch - degrees.y, minPitch, maxPitch); // mouse up looks up
        }

        Vector3 PivotGoal() => target.position + Vector3.up * pivotHeight;

        /// <summary>Two casts: one to the right finds how far out the shoulder fits, one along the straight arm from the
        /// player to the camera's place finds how far back it fits. The camera never changes shoulder: near a wall it only
        /// slides in toward the player, smoothly, so walking along walls doesn't throw the view around.</summary>
        void Place(float dt, bool snap)
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 right = rotation * Vector3.right;
            float wantedSide = Mathf.Lerp(shoulderOffset, aimShoulderOffset, aimBlend);
            bool sideBlocked = Blocked(pivot, right, wantedSide, out float sideHit);
            float allowedSide = CameraMath.AllowedDistance(wantedSide, sideHit, sideBlocked, 0.1f);
            side = snap ? allowedSide : CameraMath.NextDistance(side, allowedSide, dt, recoverTime, SidePullSpeed);

            // The arm starts at the player, not at the shoulder: a shoulder right beside a wall has no room behind it.
            Vector3 arm = right * side - rotation * Vector3.forward * (Mathf.Lerp(armLength, aimArmLength, aimBlend) * zoom);
            float length = arm.magnitude;
            arm /= length;
            bool hit = Blocked(pivot, arm, length, out float armHit);
            float allowed = CameraMath.AllowedDistance(length, armHit, hit);
            // The wait is only for walls: leaving aim mode backs out at once.
            if (hit && allowed <= distance + 0.01f) clearFor = 0f;
            else clearFor += dt;
            if (snap)
            {
                distance = allowed;
                clearFor = hit ? 0f : recoverDelay;
            }
            else if (allowed <= distance || clearFor >= recoverDelay)
                distance = CameraMath.NextDistance(distance, allowed, dt, recoverTime, PullSpeed);

            Vector3 position = pivot + arm * distance;
            position.y = Mathf.Max(position.y, target.position.y + minHeight);
            // Shake after the wall cast: it only jitters the view, within the casts' padding.
            // Paused (scaled time stopped): hold the last offset instead of jittering.
            if (Time.deltaTime > 0f)
            {
                shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
                ShakeOffset = shakeLeft > 0f ? Random.insideUnitSphere * (shakeAmplitude * shakeLeft / shakeDuration) : Vector3.zero;
            }
            transform.SetPositionAndRotation(position + ShakeOffset, rotation);
            if (view == null) view = GetComponent<Camera>();
            if (view != null) view.fieldOfView = Mathf.Lerp(normalFieldOfView, aimFieldOfView, aimBlend);
            placed = true;
        }

        /// <summary>Nearest wall or fixed obstacle along a leg (<paramref name="distance"/> is -1 when clear). Pushable props
        /// (a Rigidbody) are skipped: they come and go, and <see cref="OcclusionFader"/> hides them instead.</summary>
        bool Blocked(Vector3 from, Vector3 direction, float length, out float distance)
        {
            distance = -1f;
            if (length <= 0f) return false;
            int n = Physics.SphereCastNonAlloc(from, collisionRadius, direction, castHits, length, CollisionMask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var hit = castHits[i];
                if (hit.collider.attachedRigidbody != null) continue;
                if (hit.distance <= 0f && hit.point == Vector3.zero) continue; // already touching at the start: no direction to trust
                if (distance < 0f || hit.distance < distance) distance = hit.distance;
            }
            return distance >= 0f;
        }
    }
}
