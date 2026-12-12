using System.Linq;
using NUnit.Framework;
using UnityEngine.InputSystem;

namespace Razef.Tests
{
    public class InputBindingsTests
    {
        /// <summary>Review finding I2: Enter confirms menus, so it must not also be a Player/Attack binding
        /// (closing the pause with Enter would swing the weapon on the next frame).</summary>
        [Test]
        public void Attack_IsNotBoundToEnter()
        {
            var attack = InputSystem.actions.FindAction("Player/Attack", true);
            Assert.IsFalse(attack.bindings.Any(b => b.path == "<Keyboard>/enter"), "Player/Attack bound to Enter");
            Assert.IsTrue(attack.bindings.Any(b => b.path == "<Mouse>/leftButton"), "left click still attacks");
        }

        /// <summary>FP aim mode: hold right click (or the left trigger) to zoom over the shoulder with a ranged weapon.</summary>
        [Test]
        public void AimZoom_IsRightClickAndLeftTrigger()
        {
            var zoom = InputSystem.actions.FindAction("Player/AimZoom", true);
            Assert.AreEqual(InputActionType.Button, zoom.type);
            Assert.IsTrue(zoom.bindings.Any(b => b.path == "<Mouse>/rightButton"), "right click");
            Assert.IsTrue(zoom.bindings.Any(b => b.path == "<Gamepad>/leftTrigger"), "left trigger");
        }

        [Test]
        public void Submit_IsNotSpace()
        {
            var submit = InputSystem.actions.FindAction("UI/Submit", true);
            Assert.IsFalse(submit.controls.Any(c => c.path == "/Keyboard/space"), "Space jumps; it must not pick a card");
        }

        /// <summary>Spec 2026-11-19 §3.1: Space jumps, so dodge moves to Shift (and B on a gamepad).</summary>
        [Test]
        public void Dodge_IsShiftAndB()
        {
            var dodge = InputSystem.actions.FindAction("Player/Dodge", true);
            foreach (var path in new[] { "<Keyboard>/leftShift", "<Keyboard>/rightShift", "<Gamepad>/buttonEast" })
                Assert.IsTrue(dodge.bindings.Any(b => b.path == path), path);
            Assert.IsFalse(dodge.bindings.Any(b => b.path == "<Keyboard>/space"), "Space is Jump now");
        }

        /// <summary>Spec 2026-12-12: Tab (View on a gamepad) opens the inventory.</summary>
        [Test]
        public void Inventory_IsTabAndSelect()
        {
            var inventory = InputSystem.actions.FindAction("Player/Inventory", true);
            Assert.IsTrue(inventory.bindings.Any(b => b.path == "<Keyboard>/tab"), "Tab");
            Assert.IsTrue(inventory.bindings.Any(b => b.path == "<Gamepad>/select"), "View");
        }

        [Test]
        public void Jump_IsSpaceAndA()
        {
            var jump = InputSystem.actions.FindAction("Player/Jump", true);
            Assert.AreEqual(InputActionType.Button, jump.type);
            Assert.IsTrue(jump.bindings.Any(b => b.path == "<Keyboard>/space"), "Space");
            Assert.IsTrue(jump.bindings.Any(b => b.path == "<Gamepad>/buttonSouth"), "A");
        }
    }
}
