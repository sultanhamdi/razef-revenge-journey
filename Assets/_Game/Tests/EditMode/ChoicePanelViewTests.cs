using System;
using System.Linq;
using NUnit.Framework;
using Razef.Core;
using Razef.Editor;
using Razef.Levels;
using Razef.Progression;
using Razef.UI;
using UnityEditor;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class ChoicePanelViewTests
    {
        static void WithPanel(Action<ChoicePanelView> body)
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try { body(root.GetComponent<GameUI>().choicePanel); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void SafeRoom_ThreeCards_KeepButton_HiddenCardSkipped()
        {
            WithPanel(panel =>
            {
                var config = LoadConfig();
                var modals = new ModalStack();
                panel.Bind(modals);
                var build = new PlayerBuild(config.fists);
                var options = ChoiceGenerator.ForSafeRoom(config.armedWeapons, new System.Random(1));
                ChoiceOption picked = null;
                panel.Show(new ChoiceRequest { Title = GameManager.SafeRoomTitle, Threat = "", Options = options }, build, o => picked = o);

                Assert.IsTrue(panel.IsOpen);
                Assert.IsTrue(modals.IsOpen(panel));
                Assert.AreEqual("PILIH SENJATA", panel.titleText.text);
                Assert.IsFalse(panel.threatText.gameObject.activeSelf, "no threat row in the Safe Room");
                Assert.AreEqual(3, panel.cards.Count(c => c.gameObject.activeSelf));
                Assert.IsTrue(panel.keepUnarmedButton.gameObject.activeSelf);
                Assert.AreEqual(0, panel.Highlighted, "first card ready for the keyboard");

                panel.MoveHighlight(-1);
                Assert.AreEqual(2, panel.Highlighted, "wraps over the visible cards only (card IV hidden)");
                panel.MoveHighlight(+1);
                Assert.AreEqual(0, panel.Highlighted);

                var cardOptions = options.Where(o => o.Kind != ChoiceKind.KeepUnarmed).ToList();
                panel.MoveHighlight(+1);
                panel.SubmitHighlighted();
                Assert.AreSame(cardOptions[1], picked);
                Assert.IsFalse(panel.IsOpen);
                Assert.IsFalse(modals.AnyOpen);
            });
        }

        [Test]
        public void Cards_DisplayIconImage_WhenWeaponOrBuffHasIcon()
        {
            WithPanel(panel =>
            {
                var config = LoadConfig();
                panel.Bind(new ModalStack());
                var build = new PlayerBuild(config.fists);
                var options = ChoiceGenerator.ForSafeRoom(config.armedWeapons, new System.Random(1));
                panel.Show(new ChoiceRequest { Title = GameManager.SafeRoomTitle, Threat = "", Options = options }, build, _ => { });

                var visibleCards = panel.cards.Where(c => c.gameObject.activeSelf).ToList();
                Assert.AreEqual(3, visibleCards.Count);
                foreach (var c in visibleCards)
                {
                    Assert.IsNotNull(c.iconImage, "card has iconImage component");
                    Assert.IsTrue(c.iconImage.gameObject.activeSelf, "iconImage active when weapon has icon");
                    Assert.IsNotNull(c.iconImage.sprite, "iconImage sprite assigned from weapon");
                    Assert.IsFalse(c.iconLetter.gameObject.activeSelf, "fallback iconLetter hidden when image is present");
                }
            });
        }

        [Test]
        public void MathGate_FourCards_ThreatRow_CenteredKinds()
        {
            WithPanel(panel =>
            {
                var config = LoadConfig();
                var modals = new ModalStack();
                panel.Bind(modals);
                var build = new PlayerBuild(config.fists);
                build.Equip(LoadWeapon("sword"));
                var options = ChoiceGenerator.ForMathGate(build, config.armedWeapons, new System.Random(2));
                var next = LoadLevel(2);
                panel.Show(new ChoiceRequest
                {
                    Title = GameManager.MathGateTitle,
                    Threat = ThreatEstimate.Format(next),
                    ThreatInfo = ThreatEstimate.Summarize(next),
                    Options = options,
                }, build, _ => { });

                Assert.AreEqual("MATHGATE", panel.titleText.text);
                Assert.IsTrue(panel.threatText.gameObject.activeSelf);
                StringAssert.Contains("Ancaman berikutnya", panel.threatText.text);
                Assert.AreEqual(4, panel.cards.Count(c => c.gameObject.activeSelf));
                Assert.IsFalse(panel.keepUnarmedButton.gameObject.activeSelf);
                Assert.AreEqual(2, panel.cards.Count(c => c.kindText.text == "SENJATA BARU"));
                Assert.AreEqual(2, panel.cards.Count(c => c.kindText.text == "BUFF · PEDANG"));
                CollectionAssert.AreEqual(new[] { "I", "II", "III", "IV" }, panel.cards.Select(c => c.numeral.text).ToArray());

                panel.DebugPick(3);
                Assert.IsFalse(panel.IsOpen, "keys 1–4 still pick directly");
            });
        }

        static void ShowMathGate(ChoicePanelView panel)
        {
            var config = LoadConfig();
            panel.Bind(new ModalStack());
            var build = new PlayerBuild(config.fists);
            build.Equip(LoadWeapon("sword"));
            var next = LoadLevel(2);
            panel.Show(new ChoiceRequest
            {
                Title = GameManager.MathGateTitle,
                Threat = ThreatEstimate.Format(next),
                ThreatInfo = ThreatEstimate.Summarize(next),
                Options = ChoiceGenerator.ForMathGate(build, config.armedWeapons, new System.Random(2)),
            }, build, _ => { });
        }

        [Test]
        public void Card_StationaryPointer_DoesNotStealHighlight()
        {
            WithPanel(panel =>
            {
                ShowMathGate(panel);
                Assert.AreEqual(0, panel.Highlighted);
                panel.cards[2].OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(null) { delta = UnityEngine.Vector2.zero });
                Assert.AreEqual(0, panel.Highlighted, "the panel opened under a still cursor");
                panel.cards[2].OnPointerEnter(new UnityEngine.EventSystems.PointerEventData(null) { delta = new UnityEngine.Vector2(0f, 4f) });
                Assert.AreEqual(2, panel.Highlighted);
            });
        }

        /// <summary>Review finding: at 1024×768 (offered by RESOLUSI) the 1920×1080 canvas with match 0.5 is
        /// ~1663×1247 reference px; four cards must stay inside the panel frame and not overlap.</summary>
        [Test]
        public void MathGate_FourCards_FitInsidePanel_At4by3()
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try
            {
                var view = root.GetComponent<GameUI>().choicePanel;
                var host = new UnityEngine.GameObject("Host 4:3", typeof(UnityEngine.RectTransform));
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(host, root.scene);
                var hostRt = (UnityEngine.RectTransform)host.transform;
                hostRt.sizeDelta = new UnityEngine.Vector2(1663f, 1247f);
                view.transform.SetParent(host.transform, false);
                view.root.SetActive(true);
                foreach (var c in view.cards) c.gameObject.SetActive(true);

                var panelRt = (UnityEngine.RectTransform)view.root.transform.Find("Panel");
                var row = (UnityEngine.RectTransform)panelRt.Find("Cards");
                UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(row);

                float panelMin = XMin(panelRt), panelMax = XMax(panelRt);
                float last = float.NegativeInfinity;
                foreach (var card in view.cards)
                {
                    var rt = (UnityEngine.RectTransform)card.transform;
                    Assert.GreaterOrEqual(XMin(rt), panelMin + 4f, card.name + " left edge inside the frame");
                    Assert.LessOrEqual(XMax(rt), panelMax - 4f, card.name + " right edge inside the frame");
                    Assert.GreaterOrEqual(XMin(rt), last - 0.5f, card.name + " does not overlap the previous card");
                    Assert.GreaterOrEqual(rt.rect.width, 300f, card.name + " stays readable");
                    last = XMax(rt);
                }
                Assert.IsNotNull(row, "Cards row");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static float XMin(UnityEngine.RectTransform rt) { var c = new UnityEngine.Vector3[4]; rt.GetWorldCorners(c); return c[0].x; }
        static float XMax(UnityEngine.RectTransform rt) { var c = new UnityEngine.Vector3[4]; rt.GetWorldCorners(c); return c[2].x; }
    }
}
