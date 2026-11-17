using System.Collections.Generic;
using NUnit.Framework;
using Razef.UI;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Spec 2026-11-17 §3.5: the cursor is locked while playing and free while any menu is open.</summary>
    public class CursorLockTests
    {
        [Test]
        public void MenuOpen_FreesCursor() => Assert.AreEqual((CursorLockMode.None, true), CursorLock.StateFor(true));

        [Test]
        public void Gameplay_LocksAndHidesCursor() => Assert.AreEqual((CursorLockMode.Locked, false), CursorLock.StateFor(false));

        /// <summary>GameUI applies the cursor on PausedChanged, which only fires on the first open and the last close.</summary>
        /// <summary>Review finding I3 (WebGL): only the click that asks the browser for the pointer lock is swallowed,
        /// until it is released; a refused or slow lock never blocks attacks for longer than that one click.</summary>
        [Test]
        public void LockClick_SwallowsOnlyTheRequestingClick()
        {
            var gate = new LockClickGate();
            Assert.IsFalse(gate.Held(pressedThisFrame: true, isPressed: true, waitingForLock: true, out bool relock), "requesting click");
            Assert.IsTrue(relock, "asks for the lock");
            Assert.IsFalse(gate.Held(false, true, false, out relock), "still the same held click after the lock is granted");
            Assert.IsFalse(relock);
            Assert.IsFalse(gate.Held(false, false, false, out _), "released");
            Assert.IsTrue(gate.Held(true, true, false, out relock), "next click attacks");
            Assert.IsFalse(relock);
        }

        [Test]
        public void LockClick_NotWaiting_PassesThrough()
        {
            var gate = new LockClickGate();
            Assert.IsTrue(gate.Held(true, true, false, out bool relock));
            Assert.IsFalse(relock);
            Assert.IsTrue(gate.Held(false, true, false, out _), "held");
        }

        [Test]
        public void StackedModals_UnlockOnlyAfterLastCloses()
        {
            var stack = new ModalStack();
            var states = new List<bool>();
            stack.PausedChanged += p => states.Add(p);
            object a = new object(), b = new object();
            stack.Open(a);
            stack.Open(b);
            stack.Close(a);
            CollectionAssert.AreEqual(new[] { true }, states);
            stack.Close(b);
            CollectionAssert.AreEqual(new[] { true, false }, states);
        }
    }
}
