using System.Linq;
using NUnit.Framework;
using Razef.Progression;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class StatPreviewTests
    {
        [TearDown]
        public void TearDown() => Razef.Localization.Loc.Set(Razef.Localization.Language.Id);

        [Test]
        public void Diff_HeavyBlade_ShowsDamageBetterMoveWorse()
        {
            var sword = LoadWeapon("sword");
            var diff = StatPreview.Diff(Compute(sword), Compute(sword, LoadBuff("heavy_blade")));

            Assert.AreEqual(2, diff.Count);
            Assert.AreEqual(("Damage", "15", "25,5", false), (diff[0].Label, diff[0].Before, diff[0].After, diff[0].IsWorse));
            Assert.AreEqual(("Move", "5", "3,75", true), (diff[1].Label, diff[1].Before, diff[1].After, diff[1].IsWorse));
        }

        [Test]
        public void Diff_DualWield_CooldownLowerIsBetter_DefenseAsPercent()
        {
            var sword = LoadWeapon("sword");
            var diff = StatPreview.Diff(Compute(sword), Compute(sword, LoadBuff("dual_wield")));

            var cooldown = diff.Single(d => d.Label == "Jeda Serang");
            Assert.AreEqual(("0,5 s", "0,25 s", false), (cooldown.Before, cooldown.After, cooldown.IsWorse));
            var defense = diff.Single(d => d.Label == "Defense");
            Assert.AreEqual(("10%", "-30%", true), (defense.Before, defense.After, defense.IsWorse));
        }

        [TestCase(30.6f, "30,6")]
        [TestCase(5f, "5")]
        [TestCase(0.4761f, "0,48")]
        public void FormatNumber_UsesCommaDecimal(float value, string expected) =>
            Assert.AreEqual(expected, StatPreview.FormatNumber(value));

        /// <summary>Review Focus 5: English cards use English labels and point decimals, never a comma.</summary>
        [Test]
        public void Diff_En_UsesPointDecimalsAndEnLabels()
        {
            Razef.Localization.Loc.Set(Razef.Localization.Language.En);
            var sword = LoadWeapon("sword");
            var diff = StatPreview.Diff(Compute(sword), Compute(sword, LoadBuff("dual_wield")));
            var cooldown = diff.Single(d => d.Label == "Attack Delay");
            Assert.AreEqual(("0.5 s", "0.25 s"), (cooldown.Before, cooldown.After));
            var heavy = StatPreview.Diff(Compute(sword), Compute(sword, LoadBuff("heavy_blade")));
            Assert.AreEqual(("Damage", "15", "25.5"), (heavy[0].Label, heavy[0].Before, heavy[0].After));
            foreach (var d in diff.Concat(heavy)) Assert.IsFalse((d.Before + d.After).Contains(","), d.Label);
        }
    }
}
