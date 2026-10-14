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

        [Test]
        public void Submit_IsNotSpace()
        {
            var submit = InputSystem.actions.FindAction("UI/Submit", true);
            Assert.IsFalse(submit.controls.Any(c => c.path == "/Keyboard/space"), "Space is Dodge; it must not pick a card");
        }
    }
}
