using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.UI
{
    /// <summary>
    /// Menu input from the project-wide <c>UI</c> map (Navigate / Submit / Cancel). One per widget owner; call
    /// <see cref="Tick"/> once per Update, then read. Navigation repeats while held (<see cref="NavRepeater"/>,
    /// unscaled), so it works while the game is paused. Call <see cref="Latch"/> when a menu opens.
    /// </summary>
    public class UiInput
    {
        readonly InputAction navigate, submit, cancel, click;
        readonly NavRepeater repeatX = new NavRepeater(), repeatY = new NavRepeater();
        int x, y;

        public bool SubmitPressed { get; private set; }
        public bool CancelPressed { get; private set; }
        /// <summary>Left mouse button / tap pressed this frame (UI/Click).</summary>
        public bool ClickPressed { get; private set; }

        public UiInput()
        {
            var actions = InputSystem.actions;
            if (actions == null) return;
            actions.FindActionMap("UI", true).Enable();
            navigate = actions.FindAction("UI/Navigate", true);
            submit = actions.FindAction("UI/Submit", true);
            cancel = actions.FindAction("UI/Cancel", true);
            click = actions.FindAction("UI/Click", false);
        }

        /// <summary>Right = +1, left = −1, on press and on repeat.</summary>
        public int NavigateX() => x;

        /// <summary>Up = +1, down = −1 (the input axis, not a list index), on press and on repeat.</summary>
        public int NavigateY() => y;

        /// <summary>Ignores whatever direction is held right now until it is released (WASD is both Move and
        /// Navigate, so the key the player was walking with must not steer the menu that just opened).</summary>
        public void Latch()
        {
            Vector2 v = navigate != null ? navigate.ReadValue<Vector2>() : Vector2.zero;
            repeatX.Latch(Axis(v.x));
            repeatY.Latch(Axis(v.y));
            x = y = 0;
            SubmitPressed = CancelPressed = ClickPressed = false;
        }

        public void Tick()
        {
            float now = Time.unscaledTime;
            Vector2 v = navigate != null ? navigate.ReadValue<Vector2>() : Vector2.zero;
            x = repeatX.Step(Axis(v.x), now);
            y = repeatY.Step(Axis(v.y), now);
            SubmitPressed = submit != null && submit.WasPressedThisFrame();
            CancelPressed = cancel != null && cancel.WasPressedThisFrame();
            ClickPressed = click != null && click.WasPressedThisFrame();
        }

        static int Axis(float v) => v > 0.5f ? 1 : v < -0.5f ? -1 : 0;
    }
}
