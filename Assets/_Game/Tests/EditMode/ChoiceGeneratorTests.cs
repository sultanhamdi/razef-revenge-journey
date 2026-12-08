using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Progression;
using Razef.Stats;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class ChoiceGeneratorTests
    {
        const int Seeds = 50;

        static List<WeaponDefinition> Armed() =>
            new[] { "sword", "bow", "spear", "hammer", "staff" }.Select(LoadWeapon).ToList();

        static PlayerBuild Build(string weaponId, params string[] buffIds)
        {
            var build = new PlayerBuild(LoadWeapon("fists"));
            if (weaponId != "fists") build.Equip(LoadWeapon(weaponId));
            foreach (var b in buffIds) build.AddBuff(LoadBuff(b));
            return build;
        }

        // Review finding m4: pressing E in the Safe Room must not lock the player out of the bare-hand path.
        [Test]
        public void SafeRoom_OffersThreeDistinctArmedWeaponsThenKeepUnarmed()
        {
            for (int seed = 0; seed < Seeds; seed++)
            {
                var options = ChoiceGenerator.ForSafeRoom(Armed(), new System.Random(seed));
                Assert.AreEqual(4, options.Count);
                var weapons = options.Take(3).ToList();
                Assert.IsTrue(weapons.All(o => o.Kind == ChoiceKind.NewWeapon && !o.Weapon.isUnarmed));
                Assert.AreEqual(3, weapons.Select(o => o.Weapon).Distinct().Count());
                Assert.AreEqual(ChoiceKind.KeepUnarmed, options[3].Kind);
            }
        }

        [Test]
        public void MathGate_Armed_OffersTwoOtherWeaponsAndTwoOwnBuffs()
        {
            var build = Build("sword");
            for (int seed = 0; seed < Seeds; seed++)
            {
                var options = ChoiceGenerator.ForMathGate(build, Armed(), new System.Random(seed));
                Assert.AreEqual(4, options.Count);
                var weapons = options.Take(2).ToList();
                var buffs = options.Skip(2).ToList();
                Assert.IsTrue(weapons.All(o => o.Kind == ChoiceKind.NewWeapon && o.Weapon != build.Weapon));
                Assert.AreEqual(2, weapons.Select(o => o.Weapon).Distinct().Count());
                Assert.IsTrue(buffs.All(o => o.Kind == ChoiceKind.Buff && build.Weapon.buffs.Contains(o.Buff)));
                Assert.AreEqual(2, buffs.Select(o => o.Buff).Distinct().Count());
            }
        }

        [Test]
        public void MathGate_Unarmed_OffersFourWeaponsThenKeepUnarmed()
        {
            var build = Build("fists");
            for (int seed = 0; seed < Seeds; seed++)
            {
                var options = ChoiceGenerator.ForMathGate(build, Armed(), new System.Random(seed));
                Assert.AreEqual(5, options.Count);
                Assert.IsTrue(options.Take(4).All(o => o.Kind == ChoiceKind.NewWeapon && !o.Weapon.isUnarmed));
                Assert.AreEqual(4, options.Take(4).Select(o => o.Weapon).Distinct().Count());
                Assert.AreEqual(ChoiceKind.KeepUnarmed, options[4].Kind);
            }
        }

        [Test]
        public void MathGate_ExcludesOwnedUniqueBuff()
        {
            var build = Build("bow", "spread_shot");
            for (int seed = 0; seed < Seeds; seed++)
            {
                var buffs = ChoiceGenerator.ForMathGate(build, Armed(), new System.Random(seed))
                    .Where(o => o.Kind == ChoiceKind.Buff).ToList();
                Assert.AreEqual(2, buffs.Count);
                Assert.IsFalse(buffs.Any(o => o.Buff.id == "spread_shot"));
            }
        }

        [Test]
        public void MathGate_AllowsRepeatingNumericBuff()
        {
            var build = Build("sword", "heavy_blade");
            bool offered = Enumerable.Range(0, Seeds).Any(seed =>
                ChoiceGenerator.ForMathGate(build, Armed(), new System.Random(seed))
                    .Any(o => o.Kind == ChoiceKind.Buff && o.Buff.id == "heavy_blade"));
            Assert.IsTrue(offered);
        }

        // Spec 2026-12-09 §3.2: never offer a weapon the player already carries, held or in reserve.
        [Test]
        public void MathGate_NeverOffersTheReserveWeapon()
        {
            var build = Build("sword");
            build.Equip(LoadWeapon("bow"));
            for (int seed = 0; seed < Seeds; seed++)
            {
                var weapons = ChoiceGenerator.ForMathGate(build, Armed(), new System.Random(seed))
                    .Where(o => o.Kind == ChoiceKind.NewWeapon).Select(o => o.Weapon.id).ToList();
                Assert.AreEqual(2, weapons.Count);
                CollectionAssert.DoesNotContain(weapons, "bow");
                CollectionAssert.DoesNotContain(weapons, "sword");
            }
        }

        [Test]
        public void Preview_NewWeapon_DropsBuffs()
        {
            var build = Build("sword", "heavy_blade");
            var preview = ChoiceGenerator.Preview(build, new ChoiceOption(LoadWeapon("spear")));
            Assert.AreEqual(18f, preview.Damage, 1e-4f);
        }

        [Test]
        public void Preview_Buff_DoesNotChangeBuild()
        {
            var build = Build("sword");
            var preview = ChoiceGenerator.Preview(build, new ChoiceOption(LoadBuff("heavy_blade")));
            Assert.AreEqual(25.5f, preview.Damage, 1e-4f);
            Assert.AreEqual(0, build.Buffs.Count);
            Assert.AreEqual(15f, build.Stats.Damage, 1e-4f);
        }
    }
}
