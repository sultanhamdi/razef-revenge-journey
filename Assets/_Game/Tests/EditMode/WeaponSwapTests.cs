using NUnit.Framework;
using Razef.Combat;
using Razef.Player;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-09 §3.2: swapping to the reserve weapon (Q / RB).</summary>
    public class WeaponSwapTests
    {
        [Test]
        public void CanSwap_NeedsAReserve_Alive_AndTheSwapGapOver()
        {
            Assert.IsTrue(PlayerCombat.CanSwap(hasReserve: true, dead: false, swapCooldown: 0f));
            Assert.IsFalse(PlayerCombat.CanSwap(false, false, 0f), "nothing to swap to");
            Assert.IsFalse(PlayerCombat.CanSwap(true, true, 0f), "dead");
            Assert.IsFalse(PlayerCombat.CanSwap(true, false, 0.1f), "too soon after the last swap");
            Assert.AreEqual(0.3f, PlayerCombat.SwapGap, 1e-6f);
        }

        [Test]
        public void Health_SetMaxKeepingPercent_KeepsTheShareOfHp()
        {
            var go = new GameObject("H");
            try
            {
                var h = go.AddComponent<Health>();
                h.Initialize(100f);
                h.ApplyDamage(new DamageInfo { Amount = 50f });
                h.SetMaxKeepingPercent(70f);
                Assert.AreEqual(70f, h.Max, 1e-4f);
                Assert.AreEqual(35f, h.Current, 1e-4f);
                h.SetMaxKeepingPercent(100f);
                Assert.AreEqual(50f, h.Current, 1e-4f, "swapping back gives the HP back, no more");
            }
            finally { Object.DestroyImmediate(go); }
        }
    }
}
