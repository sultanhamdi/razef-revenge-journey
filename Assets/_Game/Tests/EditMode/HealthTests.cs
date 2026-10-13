using NUnit.Framework;
using Razef.Combat;
using UnityEngine;

namespace Razef.Tests
{
    public class HealthTests
    {
        GameObject go;
        Health health;

        [SetUp]
        public void SetUp()
        {
            go = new GameObject("HealthTest");
            health = go.AddComponent<Health>();
            health.Initialize(100f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(go);

        static DamageInfo Hit(float amount) => new DamageInfo { Amount = amount };

        [Test]
        public void ApplyDamage_UsesDefense()
        {
            health.DefenseProvider = () => -0.3f;
            Assert.AreEqual(13f, health.ApplyDamage(Hit(10f)), 1e-4f);
            Assert.AreEqual(87f, health.Current, 1e-4f);
        }

        [Test]
        public void Invulnerable_TakesNoDamage()
        {
            health.Invulnerable = true;
            Assert.AreEqual(0f, health.ApplyDamage(Hit(10f)));
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void Died_FiresOnce()
        {
            health.Initialize(10f);
            int deaths = 0;
            health.Died += _ => deaths++;
            health.ApplyDamage(Hit(15f));
            health.ApplyDamage(Hit(15f));
            Assert.AreEqual(1, deaths);
            Assert.AreEqual(0f, health.Current);
            Assert.IsTrue(health.IsDead);
        }

        [Test]
        public void SetMax_Lower_ClampsCurrent()
        {
            health.SetMax(70f);
            Assert.AreEqual(70f, health.Current);
            Assert.AreEqual(70f, health.Max);
        }

        [Test]
        public void SetMax_LowerAboveCurrent_KeepsCurrent()
        {
            health.ApplyDamage(Hit(80f));
            health.SetMax(70f);
            Assert.AreEqual(20f, health.Current, 1e-4f);
        }

        [Test]
        public void SetMax_Higher_DoesNotHeal()
        {
            health.SetMax(70f);
            health.SetMax(100f);
            Assert.AreEqual(70f, health.Current);
            Assert.AreEqual(100f, health.Max);
        }

        [TestCase(50f, 80f)]
        [TestCase(90f, 100f)]
        public void HealPercentOfMax_30(float start, float expected)
        {
            health.ApplyDamage(Hit(100f - start));
            health.HealPercentOfMax(0.3f);
            Assert.AreEqual(expected, health.Current, 1e-4f);
        }

        [Test]
        public void Heal_WhenDead_NoEffect()
        {
            health.ApplyDamage(Hit(200f));
            health.Heal(50f);
            Assert.AreEqual(0f, health.Current);
        }
    }
}
