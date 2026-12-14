using NUnit.Framework;
using Razef.PCG;

namespace Razef.Tests
{
    /// <summary>Spec 2026-11-19 §3.3: a trap reads whether the player is in the air. Only the floor trap (TrapDoor) can be
    /// jumped; blades, spears, swings and spikes strike at body height, so a jump doesn't dodge them.</summary>
    public class DungeonTrapTests
    {
        [Test]
        public void TrapTravelsBothWaysWithAFullHeightDamageWindow()
        {
            Assert.AreEqual(0f, DungeonTrap.Lift(0f, 1f));
            Assert.That(DungeonTrap.Lift(0.115f, 1f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.AreEqual(1f, DungeonTrap.Lift(0.5f, 1f));
            Assert.That(DungeonTrap.Lift(0.87f, 1f), Is.EqualTo(0.5f).Within(0.01f));
            Assert.AreEqual(0f, DungeonTrap.Lift(1f, 1f));
        }

        [Test]
        public void TrapDoor_SparesAPlayerInTheAir()
        {
            Assert.IsTrue(DungeonTrap.Hits(DungeonTrapKind.TrapDoor, playerGrounded: true));
            Assert.IsFalse(DungeonTrap.Hits(DungeonTrapKind.TrapDoor, playerGrounded: false));
        }

        [TestCase(DungeonTrapKind.Spikes)] [TestCase(DungeonTrapKind.Swing)] [TestCase(DungeonTrapKind.Spear)] [TestCase(DungeonTrapKind.Blade)]
        public void BodyHeightTraps_HitInTheAirToo(DungeonTrapKind kind)
        {
            Assert.IsTrue(DungeonTrap.Hits(kind, playerGrounded: false), kind.ToString());
            Assert.IsTrue(DungeonTrap.Hits(kind, playerGrounded: true), kind.ToString());
        }
    }
}
