using System.Linq;
using NUnit.Framework;
using Razef.AI;
using Razef.Localization;
using Razef.Stats;
using UnityEditor;

namespace Razef.Tests
{
    public class LocTests
    {
        [TearDown]
        public void TearDown() => Loc.Set(Language.Id);

        [Test]
        public void Tables_HaveSameKeys() =>
            CollectionAssert.AreEquivalent(Loc.Table(Language.Id).Keys, Loc.Table(Language.En).Keys);

        [Test]
        public void Tables_HaveNoEmDash()
        {
            foreach (var lang in new[] { Language.Id, Language.En })
                foreach (var kv in Loc.Table(lang))
                    Assert.IsFalse(kv.Value.Contains('—'), $"{lang} {kv.Key}: {kv.Value}");
        }

        [Test]
        public void Missing_FallsBackToKey_AndNeverEmpty()
        {
            Loc.Set(Language.En);
            Assert.AreEqual("no.such.key", Loc.T("no.such.key"));
            foreach (var k in Loc.Table(Language.Id).Keys) Assert.IsNotEmpty(Loc.T(k), k);
        }

        [Test]
        public void Set_RaisesChangedOnlyOnChange()
        {
            int n = 0;
            void Count() => n++;
            Loc.Changed += Count;
            try
            {
                Loc.Set(Language.En);
                Loc.Set(Language.En);
                Assert.AreEqual(1, n);
                Assert.AreEqual(Language.En, Loc.Current);
            }
            finally { Loc.Changed -= Count; }
        }

        [Test]
        public void Number_UsesLanguageDecimal()
        {
            Loc.Set(Language.Id);
            Assert.AreEqual("3,75", Loc.Number(3.75f));
            Assert.AreEqual("12", Loc.Number(12f));
            Loc.Set(Language.En);
            Assert.AreEqual("3.75", Loc.Number(3.75f));
        }

        [Test]
        public void Format_FillsArguments()
        {
            Loc.Set(Language.En);
            Assert.AreEqual("ENEMIES · 4", Loc.T("hud.enemies", 4));
            Loc.Set(Language.Id);
            Assert.AreEqual("MUSUH · 4", Loc.T("hud.enemies", 4));
        }

        static T[] All<T>() where T : UnityEngine.Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { "Assets/_Game/Data" })
                .Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToArray();

        [Test]
        public void DataAssets_AllHaveKeys()
        {
            var table = Loc.Table(Language.Id);
            foreach (var w in All<WeaponDefinition>()) Assert.IsTrue(table.ContainsKey($"weapon.{w.id}.name"), w.id);
            foreach (var b in All<BuffDefinition>())
                foreach (var part in new[] { "name", "benefit", "tradeoff" })
                    Assert.IsTrue(table.ContainsKey($"buff.{b.id}.{part}"), $"{b.id}.{part}");
            foreach (var e in All<EnemyDefinition>()) Assert.IsTrue(table.ContainsKey($"enemy.{e.id}.name"), e.id);
        }

        [Test]
        public void DataAssets_IdTextMatchesAssetFields()
        {
            Loc.Set(Language.Id);
            foreach (var w in All<WeaponDefinition>()) Assert.AreEqual(w.displayName, Loc.WeaponName(w), w.id);
            foreach (var b in All<BuffDefinition>())
            {
                Assert.AreEqual(b.displayName, Loc.BuffName(b), b.id);
                Assert.AreEqual(b.benefitText, Loc.BuffBenefit(b), b.id);
                Assert.AreEqual(b.tradeoffText, Loc.BuffTradeoff(b), b.id);
            }
        }

        [Test]
        public void Copy_MatchesSpec()
        {
            Loc.Set(Language.En);
            Assert.AreEqual("English", Loc.T("settings.lang.en"));
            Assert.AreEqual("Three weapons await their master in this lab. Choose wisely, for the road ahead offers no second chances.", Loc.T("choice.saferoom.subtitle"));
            Assert.AreEqual("The Grimoire opens for you. Every power demands a price, and your choice cannot be undone.", Loc.T("choice.mathgate.subtitle"));
            Assert.AreEqual("Magic Staff", Loc.T("weapon.staff.name"));
            Assert.AreEqual("Hammer Move penalty removed (normal Move)", Loc.T("buff.lightweight_alloy.benefit"));
            Assert.AreEqual("Razef's revenge is complete.", Loc.T("epitaph.victory.0"));
            Loc.Set(Language.Id);
            Assert.AreEqual("Indonesia", Loc.T("settings.lang.id"));
            Assert.AreEqual("Tiga senjata menunggu tuannya di lab ini. Pilih dengan bijak, karena jalan di depan tak memberi kesempatan kedua.", Loc.T("choice.saferoom.subtitle"));
            Assert.AreEqual("Grimoire terbuka untukmu. Setiap kekuatan menuntut harga, dan pilihanmu tak bisa ditarik kembali.", Loc.T("choice.mathgate.subtitle"));
            Assert.AreEqual("Pilih kartu", Loc.T("howto.key.pick"));
        }

        [Test]
        public void EnemyName_FallsBackToGivenName()
        {
            Assert.AreEqual("Mystery", Loc.EnemyName("no_such_enemy", "Mystery"));
            Assert.AreEqual("Vanguard Elite", Loc.EnemyName("vanguard_elite", "x"));
        }
    }
}
