using System;
using NUnit.Framework;
using Razef.Core;
using Razef.Editor;
using Razef.Localization;
using Razef.UI;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Razef.Tests
{
    public class VictoryTests
    {
        [TearDown]
        public void TearDown() => Loc.Set(Language.Id);

        static void WithEndScreen(Action<EndScreenView> body)
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try
            {
                var end = root.GetComponent<GameUI>().endScreen;
                end.Bind(new ModalStack());
                body(end);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static RunSummary Won(bool bareHand = false) => new RunSummary
        {
            Victory = true, BareHandRun = bareHand, PlayTime = 754f, Kills = 21, WeaponName = "Pedang", BuffNames = new[] { "Heavy Blade" },
        };

        static RunSummary Lost() => new RunSummary { Victory = false, PlayTime = 120f, Kills = 3, WeaponName = "Tinju", BuffNames = new string[0] };

        [Test]
        public void Victory_ShowsGoldLayout_GameOverDoesNot()
        {
            WithEndScreen(end =>
            {
                end.Show(Won(), () => { }, () => { }, 5);
                Assert.IsTrue(end.victory.gameObject.activeSelf, "victory layout");
                Assert.IsFalse(end.gameOverLayout.activeSelf, "game over layout hidden");
                Assert.IsTrue(end.vignetteGold.gameObject.activeInHierarchy, "gold vignette");
                Assert.IsFalse(end.vignette.gameObject.activeInHierarchy, "red vignette hidden");
                Assert.AreSame(end.victory.menu, end.ActiveMenu);

                end.Show(Lost(), () => { }, () => { }, 2);
                Assert.IsFalse(end.victory.gameObject.activeSelf);
                Assert.IsTrue(end.gameOverLayout.activeSelf);
                Assert.IsTrue(end.vignette.gameObject.activeInHierarchy, "red vignette on game over");
                Assert.AreSame(end.menu, end.ActiveMenu);
            });
        }

        [Test]
        public void Skip_FinishesReveal_WithFinalNumbers()
        {
            WithEndScreen(end =>
            {
                end.Show(Won(), () => { }, () => { }, 5);
                var v = end.victory;
                Assert.IsFalse(v.Done, "reveal running");
                Assert.AreEqual(0f, v.plaque.alpha, 1e-4f, "plaque starts hidden");
                v.Skip();
                Assert.IsTrue(v.Done);
                foreach (var g in new[] { v.crest, v.banner, v.epitaph, v.plaque, v.build, v.buttons })
                    Assert.AreEqual(1f, g.alpha, 1e-4f, g.name);
                Assert.AreEqual(RunText.Clock(754f), v.timeValue.text);
                Assert.AreEqual("21", v.killValue.text);
                Assert.AreEqual("5 / 5", end.victoryLevel.text);
                Assert.AreEqual(Vector3.one, v.titleRoot.localScale);
            });
        }

        /// <summary>Review Focus 4: the buttons only work once the reveal is done.</summary>
        [Test]
        public void Buttons_InactiveUntilDone()
        {
            WithEndScreen(end =>
            {
                int retries = 0;
                end.Show(Won(), () => retries++, () => { }, 5);
                end.ActiveMenu.Submit();
                Assert.AreEqual(0, retries, "Enter during the reveal does not press TRY AGAIN");
                end.victory.Skip();
                end.ActiveMenu.Submit();
                Assert.AreEqual(1, retries);
            });
        }

        /// <summary>Final review: the click that skips the reveal (press during it, release after) must not also press
        /// the button under the cursor.</summary>
        [Test]
        public void SkipClick_OverButton_DoesNotPressIt()
        {
            WithEndScreen(end =>
            {
                int retries = 0;
                end.Show(Won(), () => retries++, () => { }, 5);
                var button = end.victory.retryItem.gameObject;
                var click = new PointerEventData(null) { button = PointerEventData.InputButton.Left };
                ExecuteEvents.Execute(button, click, ExecuteEvents.pointerDownHandler);
                end.victory.Skip();
                ExecuteEvents.Execute(button, click, ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(0, retries, "the skip click's release does not press TRY AGAIN");

                ExecuteEvents.Execute(button, click, ExecuteEvents.pointerDownHandler);
                ExecuteEvents.Execute(button, click, ExecuteEvents.pointerClickHandler);
                Assert.AreEqual(1, retries, "a fresh click after the reveal works");
            });
        }

        [Test]
        public void BareHandBanner_OnlyWhenEarned()
        {
            WithEndScreen(end =>
            {
                end.Show(Won(bareHand: true), () => { }, () => { }, 5);
                Assert.IsTrue(end.bareHandBanner.activeSelf);
                end.Show(Won(bareHand: false), () => { }, () => { }, 5);
                Assert.IsFalse(end.bareHandBanner.activeSelf);
            });
        }

        [Test]
        public void VictoryTexts_FollowLanguage()
        {
            WithEndScreen(end =>
            {
                Loc.Set(Language.En);
                end.Show(Won(), () => { }, () => { }, 5);
                end.victory.Skip();
                StringAssert.Contains(end.victoryEpitaph.text.Trim('“', '”'), Loc.T("epitaph.victory.0") + "|" + Loc.T("epitaph.victory.1"));
                Assert.AreEqual("Pedang + Heavy Blade", end.victoryBuild.text);
            });
        }
    }
}
