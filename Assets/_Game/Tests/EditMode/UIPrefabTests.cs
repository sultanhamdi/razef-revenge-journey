using System.Linq;
using NUnit.Framework;
using Razef.UI;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class UIPrefabTests
    {
        [Test]
        public void GameUIPrefab_HasAllViews()
        {
            var prefab = LoadConfig().uiPrefab;
            Assert.IsNotNull(prefab, "GameConfig.uiPrefab");
            var ui = prefab.GetComponent<GameUI>();
            Assert.IsNotNull(ui, "GameUI");
            Assert.IsNotNull(ui.hud, "hud");
            Assert.IsNotNull(ui.choicePanel, "choicePanel");
            Assert.IsNotNull(ui.endScreen, "endScreen");
            Assert.IsNotNull(ui.pauseMenu, "pauseMenu");
            Assert.IsNotNull(ui.interactPrompt, "interactPrompt");
            Assert.AreEqual(4, ui.choicePanel.cards.Length);
            Assert.IsTrue(ui.choicePanel.cards.All(c => c != null && c.button != null && c.nameText != null && c.statsText != null));
            Assert.IsNotNull(ui.choicePanel.keepUnarmedButton, "keepUnarmedButton");
            Assert.IsNotNull(ui.endScreen.restartButton, "restartButton");
            Assert.IsNotNull(ui.endScreen.bareHandBanner, "bareHandBanner");
        }
    }
}
