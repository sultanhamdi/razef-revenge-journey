using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.Player
{
    /// <summary>Reads the project-wide <c>Player</c> action map (Assets/InputSystem_Actions.inputactions).</summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        InputAction move, aim, attack, dodge, interact, toggleDebug, pause;

        public Vector2 Move => move.ReadValue<Vector2>();
        public Vector2 AimScreen => aim.ReadValue<Vector2>();
        public bool AttackHeld => attack.IsPressed();
        public bool DodgePressed => dodge.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool ToggleDebugPressed => toggleDebug.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();

        void Awake()
        {
            var actions = InputSystem.actions;
            move = actions.FindAction("Player/Move", true);
            aim = actions.FindAction("Player/Aim", true);
            attack = actions.FindAction("Player/Attack", true);
            dodge = actions.FindAction("Player/Dodge", true);
            interact = actions.FindAction("Player/Interact", true);
            toggleDebug = actions.FindAction("Player/ToggleDebug", true);
            pause = actions.FindAction("Player/Pause", true);
        }

        void OnEnable() => InputSystem.actions.FindActionMap("Player", true).Enable();
    }
}
