using System;
using NUnit.Framework;
using Razef.Editor;
using Razef.UI;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    public class PauseMenuViewTests
    {
        static void WithGameUI(Action<GameUI> body)
        {
            var root = PrefabUtility.LoadPrefabContents(UIBuilder.PrefabPath);
            try { body(root.GetComponent<GameUI>()); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        /// <summary>Review Focus 1: Esc opens on home, pops a sub-page, closes from home; never opens while blocked.</summary>
        [Test]
        public void Escape_Layering()
        {
            WithGameUI(ui =>
            {
                var pause = ui.pauseMenu;
                var modals = new ModalStack();
                bool blocked = false;
                int restarts = 0, menus = 0;
                pause.Bind(modals, () => blocked, () => restarts++, () => menus++, () => "Level 2 / 5 · Pedang · 01:05");

                pause.HandleEscape();
                Assert.IsTrue(pause.IsOpen, "Esc opens");
                Assert.IsTrue(modals.IsOpen(pause));
                Assert.AreEqual(0, pause.pages.Current);
                Assert.AreEqual("Level 2 / 5 · Pedang · 01:05", pause.statusText.text);

                pause.pages.Open(2);
                Assert.AreEqual(2, pause.pages.Current);
                pause.HandleEscape();
                Assert.AreEqual(0, pause.pages.Current, "Esc on a sub-page goes back home");
                Assert.IsTrue(pause.IsOpen, "still paused");

                pause.HandleEscape();
                Assert.IsFalse(pause.IsOpen, "Esc on home resumes");
                Assert.IsFalse(modals.AnyOpen);

                blocked = true;
                pause.HandleEscape();
                Assert.IsFalse(pause.IsOpen, "blocked by the choice panel / end screen");
                Assert.IsFalse(modals.AnyOpen);
            });
        }

        [Test]
        public void Reopen_StartsOnHome()
        {
            WithGameUI(ui =>
            {
                var pause = ui.pauseMenu;
                var modals = new ModalStack();
                pause.Bind(modals, () => false, () => { }, () => { }, () => "");
                pause.HandleEscape();
                pause.pages.Open(1);
                pause.Close();
                Assert.IsFalse(modals.AnyOpen);
                pause.HandleEscape();
                Assert.AreEqual(0, pause.pages.Current, "a fresh pause starts on home, not the last sub-page");
                Assert.AreSame(pause.homeMenu.items[0], pause.homeMenu.Selected, "LANJUTKAN selected");
            });
        }
    }
}
