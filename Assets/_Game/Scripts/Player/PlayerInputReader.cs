using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.Player
{
    /// <summary>Reads the project-wide <c>Player</c> action map (Assets/InputSystem_Actions.inputactions).</summary>
    [DefaultExecutionOrder(-100)]
    public class PlayerInputReader : MonoBehaviour
    {
        InputAction move, look, aimZoom, attack, dodge, jump, interact, toggleDebug, pause, swap, inventory;

        public Vector2 Move => move.ReadValue<Vector2>();
        /// <summary>Raw <c>Player/Look</c>: mouse delta in pixels, or the right stick in -1..1.</summary>
        public Vector2 Look => look.ReadValue<Vector2>();
        /// <summary>True when the last Look input came from a mouse/pointer (a per-frame delta, not a rate).</summary>
        public bool LookIsPointer => look.activeControl == null || look.activeControl.device is Pointer;
        /// <summary><c>Player/AimZoom</c> (right click / left trigger) is held.</summary>
        public bool AimZoomHeld => debugAimZoom || aimZoom.IsPressed();
        bool debugAimZoom;
        /// <summary>Holds AimZoom down (scripted Play-mode checks: right click can't be pressed from a script).</summary>
        public void DebugHoldAimZoom(bool hold) => debugAimZoom = hold;
#if UNITY_WEBGL && !UNITY_EDITOR
        // The click that makes the browser lock the pointer must not also swing the weapon (LockClickGate).
        readonly Razef.UI.LockClickGate lockClick = new Razef.UI.LockClickGate();
        bool attackHeld;
        public bool AttackHeld => debugAttack || attackHeld;
#else
        public bool AttackHeld => debugAttack || attack.IsPressed();
#endif
        bool debugAttack;
        /// <summary>Holds Attack down (scripted Play-mode checks: drawing the bow needs a held button).</summary>
        public void DebugHoldAttack(bool hold) => debugAttack = hold;
        public bool DodgePressed => dodge.WasPressedThisFrame();
        /// <summary><c>Player/Jump</c> (Space / gamepad A) was pressed this frame.</summary>
        public bool JumpPressed => jump.WasPressedThisFrame();
        public bool InteractPressed => interact.WasPressedThisFrame();
        public bool ToggleDebugPressed => toggleDebug.WasPressedThisFrame();
        public bool PausePressed => pause.WasPressedThisFrame();
        /// <summary><c>Player/SwapWeapon</c> (Q / gamepad RB) was pressed this frame (spec 2026-12-09 slot senjata).</summary>
        public bool SwapPressed => swap.WasPressedThisFrame();
        /// <summary><c>Player/Inventory</c> (Tab / gamepad View) was pressed this frame (spec 2026-12-12).</summary>
        public bool InventoryPressed => inventory.WasPressedThisFrame();

        void Awake()
        {
            var actions = InputSystem.actions;
            move = actions.FindAction("Player/Move", true);
            look = actions.FindAction("Player/Look", true);
            aimZoom = actions.FindAction("Player/AimZoom", true);
            attack = actions.FindAction("Player/Attack", true);
            dodge = actions.FindAction("Player/Dodge", true);
            jump = actions.FindAction("Player/Jump", true);
            interact = actions.FindAction("Player/Interact", true);
            toggleDebug = actions.FindAction("Player/ToggleDebug", true);
            pause = actions.FindAction("Player/Pause", true);
            swap = actions.FindAction("Player/SwapWeapon", true);
            inventory = actions.FindAction("Player/Inventory", true);
        }

        void OnEnable() => InputSystem.actions.FindActionMap("Player", true).Enable();

#if UNITY_WEBGL && !UNITY_EDITOR
        void Update()
        {
            attackHeld = lockClick.Held(attack.WasPressedThisFrame(), attack.IsPressed(), Razef.UI.CursorLock.WaitingForLock, out bool relock);
            if (relock) Razef.UI.CursorLock.Relock();
        }
#endif
    }
}
