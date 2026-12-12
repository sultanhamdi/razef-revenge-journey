using System.Linq;
using NUnit.Framework;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class WeaponDataTests
    {
        static readonly string[] Armed = { "sword", "bow", "spear", "hammer", "staff" };

        [TestCase("fists", 1.5f, 0.4f, 0f, 0f, 10f)]
        [TestCase("sword", 2.5f, 0.5f, 0f, 0.10f, 15f)]
        [TestCase("bow", Razef.Stats.WeaponDefinition.UnlimitedRange, 0.6f, 0.15f, -0.15f, 18f)]
        [TestCase("spear", 4.5f, 0.8f, -0.05f, 0f, 18f)]
        [TestCase("hammer", 3.5f, 1.5f, -0.20f, 0.20f, 30f)]
        [TestCase("staff", Razef.Stats.WeaponDefinition.UnlimitedRange, 1.0f, 0f, 0f, 25f)]
        public void Weapon_MatchesSpec(string id, float range, float cooldown, float move, float defense, float damage)
        {
            var w = LoadWeapon(id);
            Assert.AreEqual(range, w.range, 1e-4f, "range");
            Assert.AreEqual(cooldown, w.attackCooldown, 1e-4f, "attackCooldown");
            Assert.AreEqual(move, w.movePercent, 1e-4f, "movePercent");
            Assert.AreEqual(defense, w.defense, 1e-4f, "defense");
            Assert.AreEqual(damage, w.damage, 1e-4f, "damage");
        }

        /// <summary>Design doc §4: bow and staff shots fly until they hit something (unlimited range), told apart by
        /// speed: a fast arrow, a slow fireball.</summary>
        [TestCase("bow", 35f)]
        [TestCase("staff", 12f)]
        public void RangedWeapon_UnlimitedRange_OwnSpeed(string id, float speed)
        {
            var w = LoadWeapon(id);
            Assert.AreEqual(Razef.Stats.WeaponDefinition.UnlimitedRange, w.range, 1e-4f, "range");
            Assert.AreEqual(speed, w.projectileSpeed, 1e-4f, "projectileSpeed");
        }

        /// <summary>Spec 2026-12-06 §3.1: seconds from click to impact, and which player attack clip plays.</summary>
        [TestCase("fists", 0.10f, 0)]
        [TestCase("sword", 0.12f, 0)]
        [TestCase("spear", 0.20f, 1)]
        [TestCase("hammer", 0.35f, 2)]
        [TestCase("bow", 0.10f, 1)]
        [TestCase("staff", 0f, 1)]
        public void Weapon_WindupAndAnimation(string id, float windup, int anim)
        {
            var w = LoadWeapon(id);
            Assert.AreEqual(windup, w.windup, 1e-4f, "windup");
            Assert.AreEqual(anim, w.attackAnimation, "attackAnimation");
        }

        /// <summary>A hit always lands before the next attack can start.</summary>
        [Test]
        public void Windup_NeverExceedsCooldown()
        {
            foreach (var id in Armed.Concat(new[] { "fists" }))
            {
                var w = LoadWeapon(id);
                var stats = Razef.Stats.StatCalculator.Compute(w, new Razef.Stats.BuffDefinition[0]);
                Assert.Less(Razef.Player.PlayerCombat.WindupFor(w, stats), stats.AttackCooldown, id);
                // Cooldown buffs (Dual Wield ×0.5, Lightning Thrust ×0.3) still leave room for the windup.
                // Overcharge's cast delay (1.2 s) passing the staff cooldown is the GDD's own trade-off.
                foreach (var b in w.buffs.Where(b => b.id != "overcharge"))
                {
                    var buffed = Razef.Stats.StatCalculator.Compute(w, new[] { b });
                    Assert.Less(Razef.Player.PlayerCombat.WindupFor(w, buffed), buffed.AttackCooldown, id + "+" + b.id);
                }
            }
        }

        [Test]
        public void Staff_WindupIsItsCastDelay()
        {
            var w = LoadWeapon("staff");
            var stats = Razef.Stats.StatCalculator.Compute(w, new Razef.Stats.BuffDefinition[0]);
            Assert.AreEqual(0.2f, Razef.Player.PlayerCombat.WindupFor(w, stats), 1e-4f);
        }

        /// <summary>Final review: a dodge anywhere in the windup cancels the hit, even one that has ended by the impact.</summary>
        [Test]
        public void HitLands_OnlyWithoutDeathOrDodgeDuringTheWindup()
        {
            Assert.IsTrue(Razef.Player.PlayerCombat.HitLands(dead: false, dodging: false, dodgesAtClick: 3, dodgesNow: 3));
            Assert.IsFalse(Razef.Player.PlayerCombat.HitLands(dead: true, dodging: false, dodgesAtClick: 3, dodgesNow: 3), "dead");
            Assert.IsFalse(Razef.Player.PlayerCombat.HitLands(dead: false, dodging: true, dodgesAtClick: 3, dodgesNow: 3), "dodging at impact");
            Assert.IsFalse(Razef.Player.PlayerCombat.HitLands(dead: false, dodging: false, dodgesAtClick: 3, dodgesNow: 4), "dodge already over");
        }

        [Test]
        public void Hammer_WindupIsTheOverheadSlam() =>
            Assert.AreEqual(0.35f, LoadWeapon("hammer").windup, 1e-4f, "hammer hits as the overhead slam lands");

        [Test]
        public void Staff_HasCastDelay() => Assert.AreEqual(0.2f, LoadWeapon("staff").castDelay, 1e-4f);

        [Test]
        public void ArmedWeapons_HaveThreeBuffs_AtMostOneUnique()
        {
            foreach (var id in Armed)
            {
                var w = LoadWeapon(id);
                Assert.AreEqual(3, w.buffs.Length, id);
                Assert.IsTrue(w.buffs.All(b => b != null), id);
                Assert.LessOrEqual(w.buffs.Count(b => b.isUniqueEffect), 1, id);
            }
        }

        [Test]
        public void Fists_IsUnarmed_WithNoBuffs()
        {
            var fists = LoadWeapon("fists");
            Assert.IsTrue(fists.isUnarmed);
            Assert.AreEqual(0, fists.buffs.Length);
            Assert.AreEqual(270f, fists.offHandRotation.y, 1e-4f,
                "the left claw turns inward instead of pointing away from the player");
            foreach (var id in Armed) Assert.IsFalse(LoadWeapon(id).isUnarmed, id);
        }

        [Test]
        public void AllWeapons_HaveVisualPrefabsAssigned()
        {
            var allIds = Armed.Concat(new[] { "fists" });
            foreach (var id in allIds)
            {
                var w = LoadWeapon(id);
                Assert.IsNotNull(w.visualPrefab, $"visualPrefab missing on {id}");
                if (id == "fists")
                    Assert.IsNotNull(w.offHandVisualPrefab, "fists missing offHandVisualPrefab");
                if (id == "bow")
                    Assert.IsNotNull(w.projectilePrefab, "bow missing projectilePrefab");
            }
        }

        /// <summary>The held bow is a bit shorter than the ~2 m character (at holdScale 1.8 it stood 2.8 m tall), but
        /// still reads as a bow from behind, not a twig.</summary>
        /// <summary>Held length of a weapon's model (longest mesh extent × holdScale), in metres.</summary>
        static float HeldLength(string id)
        {
            var weapon = LoadWeapon(id);
            float longest = 0f;
            foreach (var mf in weapon.visualPrefab.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
            {
                var size = UnityEngine.Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                longest = UnityEngine.Mathf.Max(longest, size.x, size.y, size.z);
            }
            return longest * weapon.holdScale.y;
        }

        [Test]
        public void Bow_HeldLength_IsShorterThanThePlayer() =>
            Assert.That(HeldLength("bow"), Is.InRange(1.3f, 1.8f), "held bow length");

        /// <summary>From the over-the-shoulder camera a 3.6 m staff and a 3.7 m spear (tuned for the old top-down view)
        /// tower over the ~2 m wizard. A staff reaches about the shoulder, a spear a little above the head.</summary>
        /// A one-handed sword at 2.1 m drove its tip through the floor in the slash, hiding its swing trail (2026-12-08).
        [TestCase("sword", 1.0f, 1.3f)]
        [TestCase("staff", 1.5f, 2.0f)]
        [TestCase("spear", 1.9f, 2.5f)]
        public void LongWeapons_FitTheCharacter(string id, float min, float max) =>
            Assert.That(HeldLength(id), Is.InRange(min, max), $"held {id} length");

        [Test]
        public void AllWeaponsAndBuffs_HaveIconsAssigned()
        {
            var allWeaponIds = Armed.Concat(new[] { "fists" });
            foreach (var id in allWeaponIds)
            {
                var w = LoadWeapon(id);
                Assert.IsNotNull(w.icon, $"icon missing on weapon {id}");
                foreach (var b in w.buffs)
                {
                    Assert.IsNotNull(b.icon, $"icon missing on buff {b.id}");
                }
            }
        }

        [Test]
        public void ProjectileWeapons_HaveProjectilesAssigned_AndNoDistractingFlash()
        {
            var projIds = new[] { "bow", "staff" };
            foreach (var id in projIds)
            {
                var w = LoadWeapon(id);
                Assert.IsNotNull(w.projectilePrefab, $"projectilePrefab missing on {id}");
                Assert.IsNull(w.attackVfxPrefab, $"attackVfxPrefab should be null on {id} to avoid distracting flash/aura");
            }
        }

        [Test]
        public void AllWeapons_HaveHitVfxAssigned()
        {
            var allIds = Armed.Concat(new[] { "fists" });
            foreach (var id in allIds)
            {
                var w = LoadWeapon(id);
                Assert.IsNotNull(w.hitVfxPrefab, $"hitVfxPrefab missing on {id}");
            }
        }
    }
}
