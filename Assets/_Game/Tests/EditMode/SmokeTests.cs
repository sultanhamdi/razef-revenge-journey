using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Razef.Tests
{
    public class SmokeTests
    {
        [Test]
        public void Layers_MatchProjectLayers()
        {
            Assert.AreEqual("Player", LayerMask.LayerToName(Razef.Core.Layers.Player));
            Assert.AreEqual("Enemy", LayerMask.LayerToName(Razef.Core.Layers.Enemy));
            Assert.AreEqual("Obstacle", LayerMask.LayerToName(Razef.Core.Layers.Obstacle));
            Assert.AreEqual("Projectile", LayerMask.LayerToName(Razef.Core.Layers.Projectile));
        }

        [Test]
        public void InputActions_HaveGameplayActions()
        {
            foreach (var a in new[] { "Player/Move", "Player/Aim", "Player/Attack", "Player/Dodge", "Player/Interact", "Player/ToggleDebug", "Player/Pause" })
                Assert.IsNotNull(InputSystem.actions.FindAction(a), a);
            Assert.IsTrue(string.IsNullOrEmpty(InputSystem.actions.FindAction("Player/Interact").interactions));
        }
    }
}
