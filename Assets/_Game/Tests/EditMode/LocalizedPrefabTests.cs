using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.Localization;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Razef.Tests
{
    public class LocalizedPrefabTests
    {
        static readonly string[] UiPrefabs =
        {
            UIBuilder.PrefabPath, SceneBuilder.MainMenuUIPath,
            UIPagesBuilder.HowToPlayPath, UIPagesBuilder.SettingsPath, UIPagesBuilder.CreditsPath,
        };

        static void ForEachPrefab(Action<string, GameObject> body)
        {
            foreach (var path in UiPrefabs)
            {
                var root = PrefabUtility.LoadPrefabContents(path);
                try { body(path, root); }
                finally { PrefabUtility.UnloadPrefabContents(root); }
            }
        }

        static void WithPrefab(string path, Action<GameObject> body)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { body(root); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        [Test]
        public void AllLocalizedText_KeysExist()
        {
            int count = 0;
            ForEachPrefab((path, root) =>
            {
                foreach (var lt in root.GetComponentsInChildren<LocalizedText>(true))
                {
                    count++;
                    Assert.IsTrue(Loc.Table(Language.Id).ContainsKey(lt.key), $"{path}: {lt.name} key '{lt.key}'");
                }
            });
            Assert.Greater(count, 50, "static labels are localized");
        }

        [Test]
        public void MenuRows_AreLocalized()
        {
            ForEachPrefab((path, root) =>
            {
                foreach (var item in root.GetComponentsInChildren<MenuItemView>(true))
                    Assert.IsNotNull(item.label.GetComponent<LocalizedText>(), $"{path}: row {item.name}");
            });
        }

        [Test]
        public void NoEmDash_InUiPrefabsOrMainMenuScene()
        {
            ForEachPrefab((path, root) =>
            {
                foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
                    Assert.IsFalse(t.text.Contains('—'), $"{path}: {t.name} = {t.text}");
            });
            var scene = EditorSceneManager.OpenScene(SceneBuilder.MainMenuPath, OpenSceneMode.Additive);
            try
            {
                foreach (var r in scene.GetRootGameObjects())
                    foreach (var t in r.GetComponentsInChildren<TMP_Text>(true))
                        Assert.IsFalse(t.text.Contains('—'), $"MainMenu: {t.name} = {t.text}");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }

        [Test]
        public void MainMenu_FooterIsVersionOnly()
        {
            var ui = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.MainMenuUIPath).GetComponent<MainMenuUI>();
            Assert.IsNotNull(ui.footer, "footer");
            Assert.AreEqual("v" + Application.version, ui.footer.text);
        }

        [Test]
        public void Credits_HasNoFontLine() =>
            WithPrefab(UIPagesBuilder.CreditsPath, root =>
                Assert.IsFalse(root.GetComponentsInChildren<TMP_Text>(true).Any(t => t.text.Contains("Font:")), "font credit removed"));

        [Test]
        public void HowTo_PickRowHasNoMathGate() =>
            WithPrefab(UIPagesBuilder.HowToPlayPath, root =>
            {
                var pick = root.GetComponentsInChildren<LocalizedText>(true).SingleOrDefault(l => l.key == "howto.key.pick");
                Assert.IsNotNull(pick, "pick row is localized");
                var text = pick.GetComponent<TMP_Text>().text;
                Assert.AreEqual("Pilih kartu", text);
                StringAssert.DoesNotContain("MathGate", text);
            });

        [Test]
        public void MainMenu_SubtitleHasNoDashes_AndDiamonds() =>
            WithPrefab(SceneBuilder.MainMenuUIPath, root =>
            {
                var sub = root.GetComponentsInChildren<LocalizedText>(true).Single(l => l.key == "menu.subtitle");
                Assert.AreEqual("JOURNEY", sub.GetComponent<TMP_Text>().text);
                Assert.GreaterOrEqual(sub.transform.parent.GetComponentsInChildren<UnityEngine.UI.Image>(true)
                    .Count(i => i.sprite == UiTheme.Load().diamond), 2, "two diamond ornaments flank JOURNEY");
            });
    }
}
