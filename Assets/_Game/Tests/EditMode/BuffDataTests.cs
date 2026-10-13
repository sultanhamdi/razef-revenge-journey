using System;
using System.Linq;
using NUnit.Framework;
using Razef.Stats;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class BuffDataTests
    {
        [TestCase("sword", "bloodthirsty", "MaxHP", 70f, "Lifesteal", 0.05f)]
        [TestCase("sword", "dual_wield", "AttackCooldown", 0.25f, "Defense", -0.30f)]
        [TestCase("sword", "heavy_blade", "Damage", 25.5f, "MoveSpeed", 3.75f)]
        [TestCase("bow", "spread_shot", "ProjectileCount", 3f, "Range", 7.5f)]
        [TestCase("bow", "sniper_string", "Damage", 30f, "AttackCooldown", 0.48f)]
        [TestCase("bow", "agility_draw", "MoveSpeed", 7.475f, "Damage", 8.4f)]
        [TestCase("spear", "phalanx_stance", "Defense", 0.60f, "MoveSpeed", 2.85f)]
        [TestCase("spear", "long_reach", "Range", 7.875f, "AttackCooldown", 1.04f)]
        [TestCase("spear", "lightning_thrust", "AttackCooldown", 0.24f, "Damage", 10.8f)]
        [TestCase("hammer", "earthquake", "AoERadius", 7.0f, "Damage", 18f)]
        [TestCase("hammer", "berserker_smash", "Damage", 66f, "Defense", -0.30f)]
        [TestCase("hammer", "lightweight_alloy", "MoveSpeed", 5.0f, "Knockback", 0f)]
        [TestCase("staff", "overcharge", "Damage", 50f, "CastDelay", 1.2f)]
        [TestCase("staff", "mana_shield", "Defense", 0.50f, "Range", 7.2f)]
        [TestCase("staff", "homing_missile", "HomingAngle", 45f, "Damage", 15f)]
        public void Buff_ProducesSpecStats(string weaponId, string buffId, string statA, float expectedA, string statB, float expectedB)
        {
            var weapon = LoadWeapon(weaponId);
            var buff = LoadBuff(buffId);
            Assert.IsTrue(weapon.buffs.Contains(buff), $"{buffId} belongs to {weaponId}");

            var stats = Compute(weapon, buff);
            Assert.AreEqual(expectedA, Get(stats, statA), 1e-3f, statA);
            Assert.AreEqual(expectedB, Get(stats, statB), 1e-3f, statB);
        }

        [Test]
        public void OnlySpecialEffectBuffs_AreUnique()
        {
            string[] unique = { "spread_shot", "lightweight_alloy", "homing_missile" };
            foreach (var id in new[] { "bloodthirsty", "dual_wield", "heavy_blade", "spread_shot", "sniper_string", "agility_draw",
                         "phalanx_stance", "long_reach", "lightning_thrust", "earthquake", "berserker_smash", "lightweight_alloy",
                         "overcharge", "mana_shield", "homing_missile" })
                Assert.AreEqual(unique.Contains(id), LoadBuff(id).isUniqueEffect, id);
        }

        static float Get(ComputedStats stats, string property) =>
            Convert.ToSingle(typeof(ComputedStats).GetProperty(property).GetValue(stats));
    }
}
