using NUnit.Framework;
using Razef.Levels;
using Razef.Progression;
using Razef.UI;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class RunTextTests
    {
        [TearDown]
        public void TearDown() => Razef.Localization.Loc.Set(Razef.Localization.Language.Id);

        [Test]
        public void Clock_MinutesSeconds()
        {
            Assert.AreEqual("07:42", RunText.Clock(462f));
            Assert.AreEqual("00:00", RunText.Clock(0f));
            Assert.AreEqual("00:59", RunText.Clock(59.9f));
        }

        [Test]
        public void Level_SafeRoomOrNOfSix()
        {
            Assert.AreEqual("Safe Room", RunText.Level(0));
            Assert.AreEqual("Level 3 / 6", RunText.Level(3));
        }

        [Test]
        public void Build_WeaponPlusBuffs()
        {
            Assert.AreEqual("Pedang", RunText.Build("Pedang", new string[0]));
            Assert.AreEqual("Pedang", RunText.Build("Pedang", null));
            Assert.AreEqual("Pedang + Heavy Blade", RunText.Build("Pedang", new[] { "Heavy Blade" }));
            Assert.AreEqual("Panah + Spread Shot, Sniper String", RunText.Build("Panah", new[] { "Spread Shot", "Sniper String" }));
        }

        [Test]
        public void PauseStatus_MatchesSpecFormat() =>
            Assert.AreEqual("Level 3 / 6 · Pedang + Heavy Blade · 07:42",
                RunText.PauseStatus(3, "Pedang", new[] { "Heavy Blade" }, 462f));

        [Test]
        public void Roman_OneToFour() =>
            CollectionAssert.AreEqual(new[] { "I", "II", "III", "IV" }, new[] { RunText.Roman(0), RunText.Roman(1), RunText.Roman(2), RunText.Roman(3) });

        [Test]
        public void CardTexts_WeaponAndBuff()
        {
            var config = LoadConfig();
            var spear = new ChoiceOption(LoadWeapon("spear"));
            var heavy = new ChoiceOption(LoadBuff("heavy_blade"));

            var unarmed = new PlayerBuild(config.fists);
            Assert.AreEqual("SENJATA BARU", RunText.CardKind(spear, unarmed));
            Assert.AreEqual("Ambil senjata ini", RunText.CardBenefit(spear, unarmed));
            Assert.AreEqual("", RunText.CardTradeoff(spear, unarmed));

            var sword = new PlayerBuild(config.fists);
            sword.Equip(LoadWeapon("sword"));
            Assert.AreEqual("Ganti senjata · Pedang disimpan", RunText.CardBenefit(spear, sword));
            Assert.AreEqual("", RunText.CardTradeoff(spear, sword), "nothing is lost with an empty reserve");
            sword.Equip(LoadWeapon("bow"));
            Assert.AreEqual("Ganti senjata · Panah disimpan", RunText.CardBenefit(spear, sword));
            Assert.AreEqual("Cadangan Pedang dibuang", RunText.CardTradeoff(spear, sword));
            sword.Swap();

            Assert.AreEqual("BUFF · PEDANG", RunText.CardKind(heavy, sword));
            sword.AddBuff(LoadBuff("heavy_blade"));
            Assert.AreEqual("BUFF · PEDANG · TUMPUKAN 2 (50%)", RunText.CardKind(heavy, sword));
            sword.AddBuff(LoadBuff("heavy_blade"));
            Assert.AreEqual("BUFF · PEDANG · TUMPUKAN 3 (25%)", RunText.CardKind(heavy, sword));
            Assert.AreEqual(heavy.Buff.benefitText, RunText.CardBenefit(heavy, sword));
            Assert.AreEqual(heavy.Buff.tradeoffText, RunText.CardTradeoff(heavy, sword));
        }

        // Spec 2026-12-09 §3.2: the HUD line under the held weapon, only with a reserve.
        [Test]
        public void ReserveLine_IdAndEn()
        {
            var build = new PlayerBuild(LoadConfig().fists);
            Assert.AreEqual("", RunText.ReserveLine(build));
            build.Equip(LoadWeapon("sword"));
            Assert.AreEqual("", RunText.ReserveLine(build));
            build.AddBuff(LoadBuff("heavy_blade"));
            build.Equip(LoadWeapon("bow"));
            Assert.AreEqual("Q · Cadangan: Pedang (+1 buff)", RunText.ReserveLine(build));
            build.Swap();
            Assert.AreEqual("Q · Cadangan: Panah", RunText.ReserveLine(build));
            build.AddBuff(LoadBuff("dual_wield"));
            build.Swap();
            Assert.AreEqual("Q · Cadangan: Pedang (+2 buff)", RunText.ReserveLine(build));
            Razef.Localization.Loc.Set(Razef.Localization.Language.En);
            Assert.AreEqual("Q · Reserve: Sword (+2 buffs)", RunText.ReserveLine(build));
            build.Swap();
            Assert.AreEqual("Q · Reserve: Bow", RunText.ReserveLine(build));
        }

        [Test]
        public void Stats_OneColoredLinePerDelta()
        {
            var deltas = new[]
            {
                new StatDelta { Label = "Damage", Before = "15", After = "25", IsWorse = false },
                new StatDelta { Label = "Move", Before = "5", After = "3,75", IsWorse = true },
            };
            var up = new Color(0.5f, 0.84f, 0.68f);
            var down = new Color(0.88f, 0.48f, 0.42f);
            string text = RunText.Stats(deltas, up, down);
            var lines = text.Split('\n');
            Assert.AreEqual(2, lines.Length, "no trailing newline");
            Assert.AreEqual($"<color=#{ColorUtility.ToHtmlStringRGB(up)}>Damage 15 → 25</color>", lines[0]);
            Assert.AreEqual($"<color=#{ColorUtility.ToHtmlStringRGB(down)}>Move 5 → 3,75</color>", lines[1]);
        }

        [Test]
        public void PauseStatus_En()
        {
            Razef.Localization.Loc.Set(Razef.Localization.Language.En);
            string weapon = Razef.Localization.Loc.WeaponName(LoadWeapon("sword"));
            string buff = Razef.Localization.Loc.BuffName(LoadBuff("heavy_blade"));
            Assert.AreEqual("Level 3 / 6 · Sword + Heavy Blade · 07:42", RunText.PauseStatus(3, weapon, new[] { buff }, 462f));
            Assert.AreEqual("Safe Room", RunText.Level(0));
        }

        [Test]
        public void CardTexts_En()
        {
            Razef.Localization.Loc.Set(Razef.Localization.Language.En);
            var config = LoadConfig();
            var spear = new ChoiceOption(LoadWeapon("spear"));
            var heavy = new ChoiceOption(LoadBuff("heavy_blade"));
            var unarmed = new PlayerBuild(config.fists);
            Assert.AreEqual("NEW WEAPON", RunText.CardKind(spear, unarmed));
            Assert.AreEqual("Take this weapon", RunText.CardBenefit(spear, unarmed));
            var sword = new PlayerBuild(config.fists);
            sword.Equip(LoadWeapon("sword"));
            Assert.AreEqual("Switch weapon · Sword kept", RunText.CardBenefit(spear, sword));
            sword.Equip(LoadWeapon("bow"));
            Assert.AreEqual("Reserve Sword is dropped", RunText.CardTradeoff(spear, sword));
            sword.Swap();
            Assert.AreEqual("BUFF · SWORD", RunText.CardKind(heavy, sword));
            sword.AddBuff(LoadBuff("heavy_blade"));
            Assert.AreEqual("BUFF · SWORD · STACK 2 (50%)", RunText.CardKind(heavy, sword));
            sword.AddBuff(LoadBuff("heavy_blade"));
            Assert.AreEqual("BUFF · SWORD · STACK 3 (25%)", RunText.CardKind(heavy, sword));
            Assert.AreEqual("Damage ×1.7", RunText.CardBenefit(heavy, sword));
            Assert.AreEqual("Move ×0.75", RunText.CardTradeoff(heavy, sword));
            Assert.AreEqual("Heavy Blade", heavy.DisplayName);
            Assert.AreEqual("Spear", spear.DisplayName);
            Assert.AreEqual("Stay Bare-Handed", new ChoiceOption(ChoiceKind.KeepUnarmed).DisplayName);
        }

        [Test]
        public void ThreatRow_En()
        {
            Razef.Localization.Loc.Set(Razef.Localization.Language.En);
            string row = RunText.ThreatRow(ThreatEstimate.Summarize(LoadLevel(4)), Color.gray, Color.red, Color.white);
            StringAssert.Contains("Next threat", row);
            StringAssert.Contains("4 Melee", row);
            StringAssert.Contains("2 Vanguard · 2 Flanker · 1 Shooter", row);
        }

        [Test]
        public void ThreatRow_CountsAndBreakdown()
        {
            var t = ThreatEstimate.Summarize(LoadLevel(4));
            string row = RunText.ThreatRow(t, Color.gray, Color.red, Color.white);
            StringAssert.Contains("Ancaman berikutnya", row);
            StringAssert.Contains("4 Melee", row);
            StringAssert.Contains("1 Ranged", row);
            StringAssert.Contains("2 Vanguard · 2 Flanker · 1 Shooter", row);
        }
    }
}
