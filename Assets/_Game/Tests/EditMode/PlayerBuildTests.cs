using System;
using NUnit.Framework;
using Razef.Progression;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class PlayerBuildTests
    {
        [Test]
        public void Equip_FromUnarmed_HoldsTheWeapon_NoReserve_MarksEverArmed()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            Assert.IsTrue(build.IsUnarmed);
            Assert.IsFalse(build.EverArmed);
            Assert.IsFalse(build.HasReserve);

            build.Equip(LoadWeapon("sword"));
            Assert.AreEqual("sword", build.Weapon.id);
            Assert.IsFalse(build.HasReserve, "fists are never stored");
            Assert.IsTrue(build.EverArmed);
        }

        // Spec 2026-12-09 §3.2: the held weapon and its buffs move to the reserve slot.
        [Test]
        public void Equip_WhileArmed_StoresTheHeldWeaponWithItsBuffs()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("bow"));

            Assert.AreEqual("bow", build.Weapon.id);
            Assert.AreEqual(0, build.Buffs.Count);
            Assert.AreEqual(18f, build.Stats.Damage, 1e-4f);
            Assert.IsTrue(build.HasReserve);
            Assert.AreEqual("sword", build.ReserveWeapon.id);
            CollectionAssert.AreEqual(new[] { LoadBuff("heavy_blade") }, build.ReserveBuffs);
        }

        [Test]
        public void Equip_WithAFullReserve_DropsTheOldReserve()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.Equip(LoadWeapon("bow"));
            build.AddBuff(LoadBuff("sniper_string"));
            build.Equip(LoadWeapon("spear"));

            Assert.AreEqual("spear", build.Weapon.id);
            Assert.AreEqual("bow", build.ReserveWeapon.id, "the sword was dropped");
            CollectionAssert.AreEqual(new[] { LoadBuff("sniper_string") }, build.ReserveBuffs);
        }

        [Test]
        public void Swap_ExchangesWeaponsAndBuffs_AndRecomputes()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("bow"));
            int changes = 0;
            build.Changed += () => changes++;

            Assert.IsTrue(build.Swap());
            Assert.AreEqual("sword", build.Weapon.id);
            Assert.AreEqual(15f * 1.7f, build.Stats.Damage, 1e-4f);
            Assert.AreEqual("bow", build.ReserveWeapon.id);
            Assert.AreEqual(0, build.ReserveBuffs.Count);
            Assert.AreEqual(1, changes);

            Assert.IsTrue(build.Swap());
            Assert.AreEqual("bow", build.Weapon.id);
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Swap_WithoutAReserve_DoesNothing()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            int changes = 0;
            build.Changed += () => changes++;
            Assert.IsFalse(build.Swap());
            build.Equip(LoadWeapon("sword"));
            Assert.IsFalse(build.Swap());
            Assert.AreEqual("sword", build.Weapon.id);
            Assert.AreEqual(1, changes, "only the equip");
        }

        [Test]
        public void Equip_TheHeldWeaponAgain_ChangesNothing()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("sword"));
            Assert.AreEqual(1, build.Buffs.Count);
            Assert.IsFalse(build.HasReserve);
        }

        [Test]
        public void Equip_TheReserveWeapon_SwapsToIt()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("bow"));
            build.Equip(LoadWeapon("sword"));
            Assert.AreEqual("sword", build.Weapon.id);
            Assert.AreEqual(1, build.Buffs.Count, "its buffs come back");
            Assert.AreEqual("bow", build.ReserveWeapon.id);
        }

        [Test]
        public void AddBuff_FromOtherWeapon_Throws()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Equip(LoadWeapon("sword"));
            Assert.Throws<ArgumentException>(() => build.AddBuff(LoadBuff("overcharge")));
        }

        [Test]
        public void Changed_FiresOnEquipAndAddBuff()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            int changes = 0;
            build.Changed += () => changes++;
            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("dual_wield"));
            Assert.AreEqual(2, changes);
        }

        [Test]
        public void Apply_KeepUnarmed_LeavesBuildUnchanged()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            build.Apply(new ChoiceOption(ChoiceKind.KeepUnarmed));
            Assert.IsTrue(build.IsUnarmed);
            Assert.IsFalse(build.EverArmed);
        }
    }
}
