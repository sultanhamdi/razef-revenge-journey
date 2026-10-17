using System;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Razef.Core;
using Razef.Editor;
using Razef.Levels;
using Razef.Localization;
using Razef.Progression;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class LanguageSwitchTests
    {
        [TearDown]
        public void TearDown() => Loc.Set(Language.Id);

        /// <summary>Loads a prefab and reparents <paramref name="pick"/>'s object under a plain 1920×1080 rect, so
        /// stretched layouts get a real size outside a live canvas.</summary>
        static void WithHosted<T>(string path, Func<GameObject, T> pick, Action<T> body) where T : Component
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var target = pick(root);
                var host = new GameObject("Host", typeof(RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, root.scene);
                ((RectTransform)host.transform).sizeDelta = new Vector2(1920f, 1080f);
                target.transform.SetParent(host.transform, false);
                body(target);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static bool Fits(TMP_Text t, int maxLines = 1)
        {
            t.ForceMeshUpdate();
            return !t.isTextOverflowing && t.textInfo.lineCount <= maxLines;
        }

        static ChoiceRequest MathGate(PlayerBuild build, System.Collections.Generic.List<ChoiceOption> options)
        {
            var next = LoadLevel(5);
            return new ChoiceRequest { Title = GameManager.MathGateTitle, Threat = ThreatEstimate.Format(next), ThreatInfo = ThreatEstimate.Summarize(next), Options = options };
        }

        /// <summary>Review Focus 1: switching on the Settings page re-renders its option texts and keeps every index.</summary>
        [Test]
        public void Settings_LanguageRow_SwitchesAndKeepsIndices()
        {
            WithHosted(UIPagesBuilder.SettingsPath, r => r.GetComponent<SettingsView>(), view =>
            {
                var store = new MemorySettingsStore();
                var settings = new GameSettings(store, true, 1920, 1080, 0);
                settings.Load();
                view.Bind(settings, _ => { });
                StringAssert.Contains("Indonesia", view.language.valueText.text);
                StringAssert.Contains("Layar Penuh", view.fullscreen.valueText.text);
                int fsIndex = view.fullscreen.Index, dbgIndex = view.debugOnStart.Index;

                view.language.Adjust(+1);
                Assert.AreEqual(Language.En, settings.Language);
                Assert.AreEqual(Language.En, Loc.Current, "the page switches the UI itself");
                Assert.AreEqual(1, store.GetInt(GameSettings.KeyLanguage, -1), "saved");
                StringAssert.Contains("English", view.language.valueText.text);
                StringAssert.Contains("Fullscreen", view.fullscreen.valueText.text);
                StringAssert.Contains("Off", view.debugOnStart.valueText.text);
                Assert.AreEqual(fsIndex, view.fullscreen.Index);
                Assert.AreEqual(dbgIndex, view.debugOnStart.Index);
            });
        }

        /// <summary>Review Focus 2: the saved language is applied wherever settings are applied (main menu and GameManager).</summary>
        [Test]
        public void Apply_SetsLoc()
        {
            var s = new GameSettings(new MemorySettingsStore(), Screen.fullScreen, Screen.width, Screen.height, QualitySettings.GetQualityLevel());
            s.Load();
            s.Language = Language.En;
            SettingsApplier.Apply(s);
            Assert.AreEqual(Language.En, Loc.Current);
        }

        [Test]
        public void ChoicePanel_RelabelsOnSwitch()
        {
            WithHosted(UIBuilder.PrefabPath, r => r.GetComponent<GameUI>().choicePanel, panel =>
            {
                var config = LoadConfig();
                panel.Bind(new ModalStack());
                var build = new PlayerBuild(config.fists);
                build.Equip(LoadWeapon("sword"));
                panel.Show(MathGate(build, ChoiceGenerator.ForMathGate(build, config.armedWeapons, new System.Random(2))), build, _ => { });
                Assert.AreEqual("Grimoire terbuka untukmu. Setiap kekuatan menuntut harga, dan pilihanmu tak bisa ditarik kembali.", panel.subtitleText.text);

                Loc.Set(Language.En);
                panel.Relabel();
                Assert.AreEqual("MATHGATE", panel.titleText.text);
                Assert.AreEqual("The Grimoire opens for you. Every power demands a price, and your choice cannot be undone.", panel.subtitleText.text);
                StringAssert.Contains("Next threat", panel.threatText.text);
                Assert.IsTrue(panel.cards.Any(c => c.kindText.text == "BUFF · SWORD"));
                Assert.IsTrue(panel.cards.Any(c => c.kindText.text == "NEW WEAPON"));
                foreach (var c in panel.cards)
                    Assert.IsFalse(Regex.IsMatch(c.statsText.text, @"\d,\d"), "no comma decimals in EN: " + c.statsText.text);
                Assert.IsTrue(panel.IsOpen, "relabel does not reopen or close the modal");
            });
        }

        /// <summary>Review Focus 3: the longest English strings fit their boxes.</summary>
        [Test]
        public void LongEnStrings_DoNotOverflow()
        {
            Loc.Set(Language.En);
            var config = LoadConfig();
            WithHosted(UIBuilder.PrefabPath, r => r.GetComponent<GameUI>().choicePanel, panel =>
            {
                panel.Bind(new ModalStack());
                var unarmed = new PlayerBuild(config.fists);
                panel.Show(new ChoiceRequest { Title = GameManager.SafeRoomTitle, Threat = "", Options = ChoiceGenerator.ForSafeRoom(config.armedWeapons, new System.Random(1)) }, unarmed, _ => { });
                Assert.AreEqual("CHOOSE YOUR WEAPON", panel.titleText.text);
                Assert.IsTrue(Fits(panel.titleText), "title");
                Assert.IsTrue(Fits(panel.subtitleText, 2), "Safe Room narration (2 lines max)");

                var hammer = new PlayerBuild(config.fists);
                hammer.Equip(LoadWeapon("hammer"));
                var options = new System.Collections.Generic.List<ChoiceOption>
                {
                    new ChoiceOption(LoadWeapon("staff")), new ChoiceOption(LoadWeapon("spear")),
                    new ChoiceOption(LoadBuff("lightweight_alloy")), new ChoiceOption(LoadBuff("berserker_smash")),
                };
                panel.DebugPick(0);
                panel.Show(MathGate(hammer, options), hammer, _ => { });
                Assert.IsTrue(Fits(panel.subtitleText, 2), "MathGate narration (2 lines max)");
                Assert.IsTrue(Fits(panel.threatText), "threat row");
                foreach (var c in panel.cards)
                {
                    Assert.IsTrue(Fits(c.nameText), c.nameText.text);
                    Assert.IsTrue(Fits(c.benefitText, 2), c.benefitText.text);
                    Assert.IsTrue(Fits(c.tradeoffText, 2), c.tradeoffText.text);
                }
            });
            WithHosted(UIPagesBuilder.SettingsPath, r => r.GetComponent<SettingsView>(), view =>
            {
                var label = view.debugOnStart.label.GetComponent<LocalizedText>();
                label.Refresh();
                Assert.AreEqual("AI DEBUG (F1) ON START", view.debugOnStart.label.text);
                Assert.IsTrue(Fits(view.debugOnStart.label), "AI DEBUG (F1) ON START fits");
            });
            WithHosted(UIBuilder.PrefabPath, r => r.GetComponent<GameUI>().pauseMenu, pause =>
            {
                pause.root.SetActive(true);
                string bow = Loc.WeaponName(LoadWeapon("bow"));
                var buffs = new[] { "spread_shot", "sniper_string", "agility_draw", "agility_draw" }.Select(id => Loc.BuffName(LoadBuff(id))).ToArray();
                pause.statusText.text = RunText.PauseStatus(3, bow, buffs, 754f);
                Assert.IsTrue(Fits(pause.statusText), "pause status with a 4-buff build");
            });
        }
    }
}
