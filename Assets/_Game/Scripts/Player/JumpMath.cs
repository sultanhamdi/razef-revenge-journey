using UnityEngine;

namespace Razef.Player
{
    /// <summary>Which jump a press makes: none, the ground jump, or the air (double) jump.</summary>
    public enum JumpKind { None, Ground, Air }

    /// <summary>Pure jump and dodge math (spec 2026-11-19 §3.2–3.4). The tuning values live in
    /// <see cref="PlayerController"/>, next to the dodge numbers.</summary>
    public static class JumpMath
    {
        /// <summary>Upward speed that peaks <paramref name="height"/> above the take-off under <paramref name="gravity"/>.</summary>
        public static float TakeOffSpeed(float height, float gravity) => Mathf.Sqrt(2f * gravity * Mathf.Max(0f, height));

        /// <summary>Seconds from take-off back to the same height.</summary>
        public static float AirTime(float height, float gravity) => gravity > 0f ? 2f * TakeOffSpeed(height, gravity) / gravity : 0f;

        /// <summary>The jump a press makes now (pressed at most <see cref="PlayerController.JumpBufferTime"/> ago, not
        /// dodging): the ground jump while on the ground or within <see cref="PlayerController.CoyoteTime"/> of leaving it
        /// without having jumped, otherwise an air jump while fewer than <see cref="PlayerController.MaxAirJumps"/> are used.</summary>
        public static JumpKind NextJump(float sinceGrounded, bool jumpedSinceGrounded, int airJumpsUsed, float sincePressed, bool dodging)
        {
            if (dodging || sincePressed > PlayerController.JumpBufferTime) return JumpKind.None;
            if (!jumpedSinceGrounded && sinceGrounded <= PlayerController.CoyoteTime) return JumpKind.Ground;
            return airJumpsUsed < PlayerController.MaxAirJumps ? JumpKind.Air : JumpKind.None;
        }

        /// <summary>Dodge now: pressed and off cooldown, on the ground or, once per jump, in the air (air dash).</summary>
        public static bool ShouldDodge(bool pressed, bool grounded, float cooldownLeft, bool airDashUsed) =>
            pressed && cooldownLeft <= 0f && (grounded || !airDashUsed);

        /// <summary>Smallest downward step that still reaches CharacterController.Move (its minMoveDistance is 0.001 m).</summary>
        public const float MinStickStep = 0.01f;

        /// <summary>Per-frame downward step that keeps a grounded player on the floor: never so small that Move skips it
        /// at very high frame rates (the ground would flicker).</summary>
        public static float GroundStickStep(float stickSpeed, float dt) => -Mathf.Max(stickSpeed * dt, MinStickStep);

        /// <summary>Upward speed of the dodge's small hop, so it lands as the dash ends.</summary>
        public static float DodgeHopSpeed(float gravity, float duration) => gravity * duration * 0.5f;
    }
}
