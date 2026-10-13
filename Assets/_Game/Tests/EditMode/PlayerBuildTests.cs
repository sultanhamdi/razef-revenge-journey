using System;
using NUnit.Framework;
using Razef.Progression;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class PlayerBuildTests
    {
        [Test]
        public void Equip_ClearsBuffs_AndMarksEverArmed()
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            Assert.IsTrue(build.IsUnarmed);
            Assert.IsFalse(build.EverArmed);

            build.Equip(LoadWeapon("sword"));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("bow"));

            Assert.AreEqual(0, build.Buffs.Count);
            Assert.IsTrue(build.EverArmed);
            Assert.AreEqual(12f, build.Stats.Damage, 1e-4f);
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
