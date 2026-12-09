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
        [TestCase("bow", 15f, 0.3f, 0.15f, -0.15f, 12f)]
        [TestCase("spear", 4.5f, 0.8f, -0.05f, 0f, 18f)]
        [TestCase("hammer", 3.5f, 1.5f, -0.20f, 0.20f, 30f)]
        [TestCase("staff", 12f, 1.0f, 0f, 0f, 25f)]
        public void Weapon_MatchesSpec(string id, float range, float cooldown, float move, float defense, float damage)
        {
            var w = LoadWeapon(id);
            Assert.AreEqual(range, w.range, 1e-4f, "range");
            Assert.AreEqual(cooldown, w.attackCooldown, 1e-4f, "attackCooldown");
            Assert.AreEqual(move, w.movePercent, 1e-4f, "movePercent");
            Assert.AreEqual(defense, w.defense, 1e-4f, "defense");
            Assert.AreEqual(damage, w.damage, 1e-4f, "damage");
        }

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
        [Test]
        public void Bow_HeldLength_IsShorterThanThePlayer()
        {
            var bow = LoadWeapon("bow");
            float longest = 0f;
            foreach (var mf in bow.visualPrefab.GetComponentsInChildren<UnityEngine.MeshFilter>(true))
            {
                var size = UnityEngine.Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale);
                longest = UnityEngine.Mathf.Max(longest, size.x, size.y, size.z);
            }
            float held = longest * bow.holdScale.y;
            Assert.That(held, Is.InRange(1.3f, 1.8f), $"held bow length {held:0.00} m");
        }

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
        public void MeleeWeapons_HaveAttackVfxAssigned()
        {
            var meleeIds = new[] { "sword", "spear", "hammer", "fists" };
            foreach (var id in meleeIds)
            {
                var w = LoadWeapon(id);
                Assert.IsNotNull(w.attackVfxPrefab, $"attackVfxPrefab missing on {id}");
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
