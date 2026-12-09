using NUnit.Framework;
using Razef.Stats;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class StatCalculatorTests
    {
        [Test]
        public void Defense_AddsPoints_FromWeaponAndBuff() =>
            Assert.AreEqual(-0.30f, Compute(W(defense: 0.10f), B(Mod(StatType.Defense, ModifierOp.Add, -0.40f))).Defense, 1e-4f);

        [Test]
        public void Defense_ClampsAt75Percent() =>
            Assert.AreEqual(0.75f, Compute(W(defense: 0.20f), B(Mod(StatType.Defense, ModifierOp.Add, 0.60f))).Defense, 1e-4f);

        [Test]
        public void Multiply_StacksMultiplicatively()
        {
            var heavy = B(Mod(StatType.Damage, ModifierOp.Multiply, 1.7f));
            var other = B(Mod(StatType.Damage, ModifierOp.Multiply, 1.7f));
            Assert.AreEqual(43.35f, Compute(W(damage: 15f), heavy, other).Damage, 1e-3f, "different buffs multiply in full");
            // The same buff again is weaker (spec 2026-12-09 §3.1): its second copy is the square root.
            Assert.AreEqual(15f * 1.7f * UnityEngine.Mathf.Sqrt(1.7f), Compute(W(damage: 15f), heavy, heavy).Damage, 1e-3f);
        }

        [Test]
        public void Set_AppliesAfterAdd() =>
            Assert.AreEqual(5f, Compute(W(movePercent: -0.20f), B(Mod(StatType.MovePercent, ModifierOp.Set, 0f))).MoveSpeed, 1e-4f);

        [Test]
        public void MoveSpeed_CombinesPercentAndMultiplier() =>
            Assert.AreEqual(7.475f, Compute(W(movePercent: 0.15f), B(Mod(StatType.MoveMultiplier, ModifierOp.Multiply, 1.3f))).MoveSpeed, 1e-3f);

        [Test]
        public void MaxHP_StartsAtPlayerBase() => Assert.AreEqual(100f, Compute(W()).MaxHP);

        [TestCase(10f, -0.3f, 13f)]
        [TestCase(10f, 0.9f, 2.5f)]
        [TestCase(10f, -2f, 20f)]
        public void DamageTaken_UsesClampedDefense(float incoming, float defense, float expected) =>
            Assert.AreEqual(expected, DamageMath.DamageTaken(incoming, defense), 1e-4f);
    }
}
