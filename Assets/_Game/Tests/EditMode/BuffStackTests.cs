using NUnit.Framework;
using Razef.Progression;
using Razef.Stats;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-09 §3.1: the same buff taken again works at half the strength of the copy before it.</summary>
    public class BuffStackTests
    {
        static ComputedStats With(string weapon, params string[] buffs)
        {
            var list = new BuffDefinition[buffs.Length];
            for (int i = 0; i < buffs.Length; i++) list[i] = LoadBuff(buffs[i]);
            return StatCalculator.Compute(LoadWeapon(weapon), list);
        }

        [Test]
        public void RepeatStrength_Halves()
        {
            Assert.AreEqual(1f, StatCalculator.RepeatStrength(0));
            Assert.AreEqual(0.5f, StatCalculator.RepeatStrength(1));
            Assert.AreEqual(0.25f, StatCalculator.RepeatStrength(2));
        }

        [Test]
        public void FirstPick_IsExactlyTheGddNumber()
        {
            Assert.AreEqual(15f * 1.7f, With("sword", "heavy_blade").Damage, 1e-4f);
            Assert.AreEqual(30f * 2.2f, With("hammer", "berserker_smash").Damage, 1e-4f);
            Assert.AreEqual(0.2f - 0.5f, With("hammer", "berserker_smash").Defense, 1e-4f);
        }

        [Test]
        public void SecondPick_MultiplierIsTheSquareRoot_AddIsHalf()
        {
            var s = With("hammer", "berserker_smash", "berserker_smash");
            Assert.AreEqual(30f * 2.2f * UnityEngine.Mathf.Sqrt(2.2f), s.Damage, 1e-3f);
            Assert.AreEqual(0.2f - 0.5f - 0.25f, s.Defense, 1e-4f, "the trade-off weakens too");
            var o = With("staff", "overcharge", "overcharge");
            Assert.AreEqual(0.2f + 1.0f + 0.5f, o.CastDelay, 1e-4f);
            var b = With("sword", "bloodthirsty", "bloodthirsty", "bloodthirsty");
            Assert.AreEqual(0.05f + 0.025f + 0.0125f, b.Lifesteal, 1e-4f);
        }

        [Test]
        public void ManyPicks_NeverPassTheFirstPickSquared()
        {
            var picks = new string[10];
            for (int i = 0; i < picks.Length; i++) picks[i] = "berserker_smash";
            float damage = With("hammer", picks).Damage;
            Assert.Less(damage, 30f * 2.2f * 2.2f);
            Assert.Greater(damage, With("hammer", "berserker_smash", "berserker_smash").Damage, "each pick still adds");
        }

        [Test]
        public void DifferentBuffs_StayAtFullStrength()
        {
            var s = With("sword", "heavy_blade", "dual_wield");
            Assert.AreEqual(15f * 1.7f, s.Damage, 1e-4f);
            Assert.AreEqual(0.5f * 0.5f, s.AttackCooldown, 1e-4f);
        }

        [Test]
        public void TimesOwned_CountsTheSameBuff()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.AddBuff(LoadBuff("dual_wield"));
            build.AddBuff(LoadBuff("heavy_blade"));
            Assert.AreEqual(2, build.TimesOwned(LoadBuff("heavy_blade")));
            Assert.AreEqual(1, build.TimesOwned(LoadBuff("dual_wield")));
            Assert.AreEqual(0, build.TimesOwned(LoadBuff("bloodthirsty")));
        }
    }
}
