using System.Collections.Generic;
using NUnit.Framework;
using Razef.UI;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Razef.Tests
{
    public class MenuListTests
    {
        GameObject root;
        UiTheme theme;

        [SetUp]
        public void SetUp()
        {
            root = new GameObject("MenuListTest", typeof(RectTransform));
            theme = ScriptableObject.CreateInstance<UiTheme>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            Object.DestroyImmediate(theme);
        }

        T Item<T>(string name) where T : MenuItemView
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root.transform, false);
            var item = go.AddComponent<T>();
            item.theme = theme;
            item.label = Child<TextMeshProUGUI>(go, "Label");
            item.highlight = Child<Image>(go, "Highlight");
            return item;
        }

        static T Child<T>(GameObject parent, string name) where T : Component
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent.transform, false);
            return go.AddComponent<T>();
        }

        MenuList List(params MenuItemView[] items)
        {
            var list = root.AddComponent<MenuList>();
            list.items = new List<MenuItemView>(items);
            return list;
        }

        [Test]
        public void Select_FirstAvailableOnEnable_SkipsHidden()
        {
            var a = Item<MenuButtonItem>("A");
            var b = Item<MenuButtonItem>("B");
            var c = Item<MenuButtonItem>("C");
            a.gameObject.SetActive(false);
            var list = List(a, b, c);
            list.SelectFirst(); // what OnEnable does (OnEnable does not run in EditMode)
            Assert.AreSame(b, list.Selected);
            Assert.IsTrue(b.highlight.enabled);
            Assert.IsFalse(c.highlight.enabled);
        }

        [Test]
        public void Hover_MovesSelection()
        {
            var a = Item<MenuButtonItem>("A");
            var b = Item<MenuButtonItem>("B");
            var c = Item<MenuButtonItem>("C");
            var list = List(a, b, c);
            list.SelectFirst();
            list.Step(+1);
            Assert.AreSame(b, list.Selected);

            c.OnPointerEnter(null);
            Assert.AreSame(c, list.Selected);
            Assert.IsTrue(c.highlight.enabled);
            Assert.AreEqual(theme.menuOn, c.label.color);
            Assert.IsFalse(b.highlight.enabled);
            Assert.AreEqual(theme.menuIdle, b.label.color);
        }

        /// <summary>Review finding: a menu that opens under a resting mouse cursor (it aims, so it sits mid-screen)
        /// must keep its default row; only real pointer movement counts as hover.</summary>
        [Test]
        public void Hover_StationaryPointer_DoesNotSteal()
        {
            var a = Item<MenuButtonItem>("A");
            var b = Item<MenuButtonItem>("B");
            var list = List(a, b);
            list.SelectFirst();

            b.OnPointerEnter(new PointerEventData(null) { delta = Vector2.zero });
            Assert.AreSame(a, list.Selected, "the row appeared under a still pointer");

            b.OnPointerEnter(new PointerEventData(null) { delta = new Vector2(3f, 0f) });
            Assert.AreSame(b, list.Selected, "moving onto the row selects it");
        }

        [Test]
        public void Keyboard_WrapsSkipsDisabled_AndSubmitActivates()
        {
            var a = Item<MenuButtonItem>("A");
            var b = Item<MenuButtonItem>("B");
            var c = Item<MenuButtonItem>("C");
            b.interactable = false;
            var list = List(a, b, c);
            list.SelectFirst();
            Assert.AreSame(a, list.Selected);
            list.Step(+1);
            Assert.AreSame(c, list.Selected, "disabled row skipped");
            list.Step(+1);
            Assert.AreSame(a, list.Selected, "wraps down");
            list.Step(-1);
            Assert.AreSame(c, list.Selected, "wraps up");

            int activated = 0;
            c.Activated += () => activated++;
            a.Activated += () => Assert.Fail("only the selected row activates");
            list.Submit();
            Assert.AreEqual(1, activated);

            b.OnPointerEnter(null);
            Assert.AreSame(c, list.Selected, "hovering a disabled row does not select it");
            Assert.AreEqual(theme.muted, b.label.color);
        }

        [Test]
        public void Stepper_AdjustWrapsAndRaisesChanged()
        {
            var s = Item<MenuStepperItem>("Stepper");
            s.valueText = Child<TextMeshProUGUI>(s.gameObject, "Value");
            s.SetOptions(new[] { "Mati", "Aktif" }, 1);
            StringAssert.Contains("Aktif", s.valueText.text);

            var changes = new List<int>();
            s.Changed += changes.Add;
            s.Adjust(+1);
            Assert.AreEqual(0, s.Index);
            CollectionAssert.AreEqual(new[] { 0 }, changes);
            StringAssert.Contains("Mati", s.valueText.text);

            s.Activate();
            Assert.AreEqual(1, s.Index, "Enter steps forward");
        }

        [Test]
        public void Slider_AdjustClampsAndSteps()
        {
            var s = Item<MenuSliderItem>("Slider");
            s.slider = Child<Slider>(s.gameObject, "Slider");
            s.valueText = Child<TextMeshProUGUI>(s.gameObject, "Value");
            var changes = new List<float>();
            s.Changed += changes.Add;

            s.Value = 0.95f;
            s.Adjust(+1);
            Assert.AreEqual(1f, s.Value, 1e-5f);
            StringAssert.Contains("100%", s.valueText.text);

            s.Value = 0.05f;
            s.Adjust(-1);
            Assert.AreEqual(0f, s.Value, 1e-5f);

            s.Value = 0.5f;
            s.Adjust(+1);
            Assert.AreEqual(0.6f, s.Value, 1e-4f);
            Assert.AreEqual(3, changes.Count, "each Adjust raises Changed once");
        }
    }
}
