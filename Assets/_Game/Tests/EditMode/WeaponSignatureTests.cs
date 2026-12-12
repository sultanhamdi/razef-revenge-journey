using NUnit.Framework;
using Razef.AI;
using Razef.Player;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    /// <summary>Spec 2026-12-12 ciri khas senjata: hammer charge, spear lunge, fists flurry.</summary>
    public class WeaponSignatureTests
    {
        [Test]
        public void Hammer_Tap_IsTheGddSlam()
        {
            var plan = HammerCharge.Plan(AttackPlan.Plain(0.35f, 2), 0f, 8f);
            Assert.IsFalse(plan.Scales);
            Assert.AreEqual(0.35f, plan.Windup, 1e-4f);
        }

        [Test]
        public void Hammer_FullCharge_ScalesDamageAreaAndKnockback()
        {
            var hammer = Compute(LoadWeapon("hammer"));
            var plan = HammerCharge.Plan(AttackPlan.Plain(0.35f, 2), 1f, hammer.Knockback);
            var slam = hammer.Scaled(plan.DamageScale, plan.SpeedScale, plan.KnockbackAdd, plan.AreaScale);
            Assert.AreEqual(48f, slam.Damage, 1e-3f);
            Assert.AreEqual(4.55f, slam.AoERadius, 1e-3f);
            Assert.AreEqual(12f, slam.Knockback, 1e-3f);
            Assert.AreEqual(3.5f, hammer.AoERadius, 1e-3f, "original unchanged");
        }

        [Test]
        public void Hammer_LightweightAlloy_KeepsKnockbackZero()
        {
            var light = Compute(LoadWeapon("hammer"), LoadBuff("lightweight_alloy"));
            Assert.AreEqual(0f, light.Knockback + HammerCharge.Plan(AttackPlan.Plain(0.35f, 2), 1f, light.Knockback).KnockbackAdd, 1e-4f);
        }

        /// <summary>Charging must not beat tapping by much: 20 DPS tapped, about 21 charged.</summary>
        [Test]
        public void Hammer_ChargedDps_StaysCloseToTapped()
        {
            var w = Compute(LoadWeapon("hammer"));
            float tap = w.Damage / w.AttackCooldown;
            float charged = w.Damage * HammerCharge.FullDamage / (w.AttackCooldown + HammerCharge.FullTime);
            Assert.That(charged / tap, Is.InRange(1f, 1.1f));
        }

        [Test]
        public void Lunge_PressDuringADodge_GoesWhenItEnds()
        {
            var lunge = new SpearLunge();
            Assert.IsFalse(lunge.Tick(0.02f, true, true, true));
            Assert.IsTrue(lunge.Queued);
            Assert.IsTrue(lunge.Tick(0.02f, false, false, true));
            Assert.IsFalse(lunge.Tick(0.02f, false, true, true), "once per dodge");
        }

        [Test]
        public void Lunge_PressJustAfterADodge_Counts_ButNotLater()
        {
            var lunge = new SpearLunge();
            lunge.Tick(0.02f, true, false, true);
            Assert.IsTrue(lunge.Tick(0.1f, false, true, true));
            lunge.Tick(0.02f, true, false, true);
            Assert.IsFalse(lunge.Tick(0.25f, false, true, true));
        }

        [Test]
        public void Lunge_NeverWithoutADodge_OrForAHeldButton()
        {
            var lunge = new SpearLunge();
            Assert.IsFalse(lunge.Tick(0.02f, false, true, true), "no dodge");
            lunge.Tick(0.02f, true, false, true);
            Assert.IsFalse(lunge.Tick(0.02f, false, false, true), "held since before the dodge");
        }

        [Test]
        public void Lunge_WaitsForTheCooldown_ThenGivesUp()
        {
            var lunge = new SpearLunge();
            lunge.Tick(0.02f, true, true, false);
            Assert.IsFalse(lunge.Tick(0.1f, false, false, false));
            Assert.IsTrue(lunge.Queued);
            Assert.IsFalse(lunge.Tick(0.15f, false, false, true));
            Assert.IsFalse(lunge.Queued);
        }

        [Test]
        public void Fists_ThirdHitStaggers_AndTheDpsStaysGdd()
        {
            var fists = LoadWeapon("fists");
            float cooldowns = 0f;
            for (int step = 1; step <= 3; step++)
            {
                var plan = FistCombo.Plan(AttackPlan.Plain(fists.windup, 0), step);
                cooldowns += fists.attackCooldown * plan.CooldownScale;
                Assert.AreEqual(step == 3 ? 0.5f : 0f, plan.Stagger, 1e-4f);
                Assert.Less(plan.Windup, fists.attackCooldown * plan.CooldownScale);
                Assert.AreEqual(1f, plan.DamageScale, 1e-4f);
            }
            Assert.AreEqual(25f, 3f * fists.damage / cooldowns, 1e-2f);
        }

        [Test]
        public void Stagger_CannotChain()
        {
            var s = new Stagger();
            Assert.IsTrue(s.TryStart(10f, 0.5f));
            Assert.IsTrue(s.IsActive(10.4f));
            Assert.IsFalse(s.IsActive(10.5f));
            Assert.IsFalse(s.TryStart(12.4f, 0.5f), "still immune");
            Assert.IsTrue(s.TryStart(12.5f, 0.5f));
        }
    }
}
