using System.Linq;
using NUnit.Framework;
using Razef.UI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class UIPrefabTests
    {
        static GameUI LoadGameUI()
        {
            var prefab = LoadConfig().uiPrefab;
            Assert.IsNotNull(prefab, "GameConfig.uiPrefab");
            var ui = prefab.GetComponent<GameUI>();
            Assert.IsNotNull(ui, "GameUI");
            return ui;
        }

        /// <summary>Spec 2026-11-17 §3.6: a small crosshair at the exact screen centre that never eats clicks.</summary>
        [Test]
        public void Hud_HasCentredCrosshair()
        {
            var crosshair = LoadGameUI().hud.crosshair;
            Assert.IsNotNull(crosshair, "hud.crosshair");
            Assert.AreEqual("Crosshair", crosshair.name);
            var rect = (UnityEngine.RectTransform)crosshair.transform;
            Assert.AreEqual(new UnityEngine.Vector2(0.5f, 0.5f), rect.anchorMin);
            Assert.AreEqual(new UnityEngine.Vector2(0.5f, 0.5f), rect.anchorMax);
            Assert.AreEqual(UnityEngine.Vector2.zero, rect.anchoredPosition);
            var image = crosshair.GetComponent<UnityEngine.UI.Image>();
            Assert.IsNotNull(image, "Image");
            Assert.IsFalse(image.raycastTarget, "must not block clicks");
        }

        [Test]
        public void GameUIPrefab_HasAllViews()
        {
            var ui = LoadGameUI();
            Assert.IsNotNull(ui.hud, "hud");
            Assert.IsNotNull(ui.choicePanel, "choicePanel");
            Assert.IsNotNull(ui.endScreen, "endScreen");
            Assert.IsNotNull(ui.pauseMenu, "pauseMenu");
            Assert.IsNotNull(ui.interactPrompt, "interactPrompt");

            var hud = ui.hud;
            Assert.IsTrue(hud.hpFill && hud.hpText && hud.weaponSwatch && hud.weaponText && hud.buffsText && hud.reserveText && hud.dodgeFill && hud.staminaFill && hud.staminaGroup && hud.drawRing && hud.drawRingTrack && hud.levelText && hud.enemiesText, "HUD fields");

            Assert.AreEqual(4, ui.choicePanel.cards.Length);
            Assert.IsTrue(ui.choicePanel.cards.All(c => c != null && c.numeral && c.iconLetter && c.iconImage && c.diamondFrame && c.nameText && c.kindText
                && c.benefitText && c.tradeoffText && c.statsText && c.frame && c.glow), "card fields");
            Assert.IsNotNull(ui.choicePanel.keepUnarmedButton, "keepUnarmedButton");
            Assert.IsNotNull(ui.choicePanel.theme, "choicePanel.theme");

            Assert.IsNotNull(ui.endScreen.bareHandBanner, "bareHandBanner");
            Assert.IsNotNull(ui.endScreen.vignette, "vignette");

            var pause = ui.pauseMenu;
            CollectionAssert.AreEqual(new[] { "LANJUTKAN", "CARA MAIN", "PENGATURAN", "ULANG RUN", "MENU UTAMA", "KELUAR" },
                pause.homeMenu.items.Select(i => i.label.text).ToArray());
            Assert.AreEqual(3, pause.pages.pages.Length);
            Assert.IsTrue(pause.pages.pages[1].GetComponentInChildren<HowToPlayView>(true) == pause.howTo, "page 1 = Cara Main");
            Assert.IsTrue(pause.pages.pages[2].GetComponentInChildren<SettingsView>(true) == pause.settings, "page 2 = Pengaturan");
            Assert.IsNotNull(pause.statusText, "statusText");
        }

        [Test]
        public void ChoiceCards_AllTextCentered()
        {
            var ui = LoadGameUI();
            foreach (var card in ui.choicePanel.cards)
                foreach (var t in card.GetComponentsInChildren<TMPro.TMP_Text>(true))
                    Assert.AreEqual(TMPro.HorizontalAlignmentOptions.Center, t.horizontalAlignment, card.name + "/" + t.name);
        }

        [Test]
        public void EndScreen_HasRetryAndMainMenu()
        {
            var end = LoadGameUI().endScreen;
            Assert.IsTrue(end.menu.horizontal);
            CollectionAssert.AreEqual(new[] { "COBA LAGI", "MENU UTAMA" }, end.menu.items.Select(i => i.label.text).ToArray());
            Assert.AreSame(end.retryItem, end.menu.items[0]);
            Assert.AreSame(end.mainMenuItem, end.menu.items[1]);

            var v = end.victory;
            Assert.IsNotNull(v, "VictoryReveal");
            Assert.IsTrue(v.menu.horizontal);
            CollectionAssert.AreEqual(new[] { "COBA LAGI", "MENU UTAMA" }, v.menu.items.Select(i => i.label.text).ToArray());
            Assert.AreSame(v.retryItem, v.menu.items[0]);
            Assert.AreSame(v.mainMenuItem, v.menu.items[1]);
        }
    }
}
