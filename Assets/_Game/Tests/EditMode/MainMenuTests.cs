using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.Tests
{
    public class MainMenuTests
    {
        static MainMenuUI LoadPrefab()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(SceneBuilder.MainMenuUIPath);
            Assert.IsNotNull(prefab, SceneBuilder.MainMenuUIPath);
            var ui = prefab.GetComponent<MainMenuUI>();
            Assert.IsNotNull(ui, "MainMenuUI");
            return ui;
        }

        [Test]
        public void BuildSettings_MainMenuFirstThenGame()
        {
            var scenes = EditorBuildSettings.scenes;
            CollectionAssert.AreEqual(new[] { SceneBuilder.MainMenuPath, SceneBuilder.GamePath }, scenes.Select(s => s.path).ToArray());
            Assert.IsTrue(scenes.All(s => s.enabled));
            StringAssert.EndsWith("/" + SceneFlow.MainMenu + ".unity", SceneBuilder.MainMenuPath);
            StringAssert.EndsWith("/" + SceneFlow.Game + ".unity", SceneBuilder.GamePath);
        }

        [Test]
        public void MainMenuPrefab_HomeItemsInOrder()
        {
            var ui = LoadPrefab();
            CollectionAssert.AreEqual(new[] { "MULAI", "CARA MAIN", "PENGATURAN", "KREDIT", "KELUAR" },
                ui.homeMenu.items.Select(i => i.label.text).ToArray());
            Assert.AreEqual(4, ui.pages.pages.Length);
            Assert.IsTrue(ui.pages.pages.All(p => p != null));
            Assert.IsNotNull(ui.howTo, "howTo");
            Assert.IsNotNull(ui.settings, "settings");
            Assert.IsNotNull(ui.credits, "credits");
            Assert.IsNotNull(ui.fade, "fade");
            Assert.IsTrue(ui.pages.pages[1].GetComponentInChildren<HowToPlayView>(true) == ui.howTo);
            Assert.IsTrue(ui.pages.pages[2].GetComponentInChildren<SettingsView>(true) == ui.settings);
            Assert.IsTrue(ui.pages.pages[3].GetComponentInChildren<CreditsView>(true) == ui.credits);
        }

        [Test]
        public void MainMenuPrefab_HasSilhouetteAndMotes()
        {
            var ui = LoadPrefab();
            var theme = UiTheme.Load();
            Assert.IsTrue(ui.GetComponentsInChildren<Image>(true).Any(i => i.sprite == theme.alchemist), "alchemist image");
            Assert.IsNotNull(ui.GetComponentInChildren<MoteField>(true), "MoteField");
            Assert.AreSame(theme, ui.theme);
        }

        [Test]
        public void MainMenuScene_HasUIEventSystemAndCamera()
        {
            var scene = EditorSceneManager.OpenScene(SceneBuilder.MainMenuPath, OpenSceneMode.Additive);
            try
            {
                var roots = scene.GetRootGameObjects();
                Assert.IsTrue(roots.Any(r => r.GetComponent<MainMenuUI>() != null), "MainMenuUI instance");
                Assert.IsTrue(roots.Any(r => r.GetComponent<UnityEngine.EventSystems.EventSystem>() != null), "EventSystem");
                Assert.IsTrue(roots.Any(r => r.GetComponent<Camera>() != null), "Camera");
            }
            finally { EditorSceneManager.CloseScene(scene, true); }
        }
    }
}
