using UnityEngine;

namespace Razef.UI
{
    /// <summary>Spec 2026-11-17 §3.5: the over-the-shoulder camera turns with the mouse, so the cursor is locked and
    /// hidden while playing and free whenever a menu is open. GameUI applies it on <see cref="ModalStack.PausedChanged"/>;
    /// the main menu always frees it.</summary>
    public static class CursorLock
    {
        static bool wantLocked;

        public static (CursorLockMode mode, bool visible) StateFor(bool menuOpen) =>
            menuOpen ? (CursorLockMode.None, true) : (CursorLockMode.Locked, false);

        public static void Apply(bool menuOpen)
        {
            var (mode, visible) = StateFor(menuOpen);
            wantLocked = !menuOpen;
            Cursor.lockState = mode;
            Cursor.visible = visible;
        }

        /// <summary>Gameplay wants the cursor locked but the platform hasn't granted it yet (a browser only locks the
        /// pointer after a click, and releases it on Esc or focus loss).</summary>
        public static bool WaitingForLock => wantLocked && Cursor.lockState != CursorLockMode.Locked;

        /// <summary>Asks again; a browser grants it when called from a click.</summary>
        public static void Relock()
        {
            if (!wantLocked) return;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => wantLocked = false;
    }

    /// <summary>WebGL: a click made while gameplay waits for the pointer lock asks for it and is swallowed until it is
    /// released, so it doesn't also swing the weapon. Only that click: a refused or slow lock never blocks attacks for
    /// longer (review finding I3).</summary>
    public sealed class LockClickGate
    {
        bool swallowing;

        /// <summary>Whether the attack button counts as held this frame; <paramref name="relock"/> says to ask for the lock.</summary>
        public bool Held(bool pressedThisFrame, bool isPressed, bool waitingForLock, out bool relock)
        {
            relock = pressedThisFrame && waitingForLock;
            if (relock) swallowing = true;
            if (swallowing && !isPressed) swallowing = false;
            return !swallowing && isPressed;
        }
    }
}
