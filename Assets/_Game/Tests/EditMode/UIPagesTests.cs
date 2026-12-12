using System;
using System.Linq;
using NUnit.Framework;
using Razef.Editor;
using Razef.UI;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    public class UIPagesTests
    {
        static void WithPrefab(string path, Action<GameObject> body)
        {
            Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(path), path);
            var root = PrefabUtility.LoadPrefabContents(path);
            try { body(root); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        static string[] Texts(GameObject root) =>
            root.GetComponentsInChildren<TMP_Text>(true).Select(t => t.text).ToArray();

        static void AssertContains(string[] texts, string expected) =>
            Assert.IsTrue(texts.Any(t => t.Contains(expected)), $"no text contains \"{expected}\"");

        [Test]
        public void SettingsPrefab_HasRowsInOrder()
        {
            WithPrefab(UIPagesBuilder.SettingsPath, root =>
            {
                var view = root.GetComponent<SettingsView>();
                Assert.IsNotNull(view, "SettingsView");
                CollectionAssert.AreEqual(
                    new[] { "BAHASA", "LAYAR", "RESOLUSI", "KUALITAS GRAFIS", "VOLUME UTAMA", "MUSIK", "EFEK", "SENSITIVITAS KAMERA", "AI DEBUG (F1) SAAT MULAI", "KEMBALI" },
                    view.menu.items.Select(i => i.label.text).ToArray());
                Assert.AreSame(view.language, view.menu.items[0]);
                Assert.AreSame(view.fullscreen, view.menu.items[1]);
                Assert.AreSame(view.resolution, view.menu.items[2]);
                Assert.AreSame(view.quality, view.menu.items[3]);
                Assert.AreSame(view.master, view.menu.items[4]);
                Assert.AreSame(view.music, view.menu.items[5]);
                Assert.AreSame(view.sfx, view.menu.items[6]);
                Assert.AreSame(view.lookSensitivity, view.menu.items[7]);
                Assert.AreSame(view.debugOnStart, view.menu.items[8]);
                Assert.AreSame(view.back, view.menu.items[9]);
                Assert.IsNotNull(root.GetComponent<CanvasGroup>(), "page CanvasGroup");
            });
        }

        [Test]
        public void CreditsPrefab_ShowsMembersExactly()
        {
            WithPrefab(UIPagesBuilder.CreditsPath, root =>
            {
                var view = root.GetComponent<CreditsView>();
                Assert.IsNotNull(view, "CreditsView");
                Assert.IsNotNull(view.back, "back");
                var texts = Texts(root);
                foreach (var (name, nrp) in Credits.Members)
                {
                    Assert.Contains(name, texts);
                    Assert.Contains(nrp, texts);
                }
                Assert.Contains("KREDIT", texts);
                Assert.Contains("ETS Gim Cerdas · Razef's Revenge Journey", texts);
            });
        }

        [Test]
        public void HowToPlayPrefab_HasControlsAndLegend()
        {
            WithPrefab(UIPagesBuilder.HowToPlayPath, root =>
            {
                var view = root.GetComponent<HowToPlayView>();
                Assert.IsNotNull(view, "HowToPlayView");
                Assert.AreEqual(1, view.menu.items.Count);
                Assert.AreSame(view.back, view.menu.items[0]);
                var texts = Texts(root);
                foreach (var s in new[] { "CARA MAIN", "WASD", "Mouse", "Klik kiri", "Klik kanan", "Shift", "Space", "Loncat", "Tab", "Esc", "F1", "ALUR", "LEGENDA F1", "KEMBALI" })
                    AssertContains(texts, s);
            });
        }

        [Test]
        public void SettingsView_Bind_WritesThroughAndSaves()
        {
            WithPrefab(UIPagesBuilder.SettingsPath, root =>
            {
                var view = root.GetComponent<SettingsView>();
                var store = new MemorySettingsStore();
                var settings = new GameSettings(store, false, 1280, 720, 0);
                settings.Load();
                int applied = 0;
                view.Bind(settings, _ => applied++);

                Assert.AreEqual(0.8f, view.master.Value, 1e-4f, "slider shows the setting");
                view.master.Adjust(-1);
                Assert.AreEqual(0.7f, settings.MasterVolume, 1e-4f);
                Assert.IsTrue(store.Has(GameSettings.KeyMaster), "saved");
                Assert.AreEqual(0.7f, store.GetFloat(GameSettings.KeyMaster, -1f), 1e-4f);
                Assert.AreEqual(1, applied, "applied once");

                view.debugOnStart.Adjust(+1);
                Assert.IsTrue(settings.DebugOnStart);
                view.fullscreen.Adjust(+1);
                Assert.IsTrue(settings.Fullscreen);
                Assert.AreEqual(3, applied);

                view.Bind(settings, _ => applied++);
                view.music.Adjust(+1);
                Assert.AreEqual(4, applied, "re-binding does not double-subscribe");
            });
        }

        /// <summary>Review Focus 3 (shown half): a saved size the display no longer offers is replaced by a real
        /// one, both in the settings and in the RESOLUSI row.</summary>
        [Test]
        public void SettingsView_Bind_UnavailableResolution_ShowsARealOne()
        {
            WithPrefab(UIPagesBuilder.SettingsPath, root =>
            {
                var view = root.GetComponent<SettingsView>();
                var store = new MemorySettingsStore();
                store.SetInt(GameSettings.KeyWidth, 12345);
                store.SetInt(GameSettings.KeyHeight, 678);
                var settings = new GameSettings(store, false, 1280, 720, 0);
                settings.Load();
                Assert.AreEqual(12345, settings.Width, "precondition: the stale size is loaded");

                view.Bind(settings, _ => { });
                Assert.AreNotEqual((12345, 678), (settings.Width, settings.Height), "resolved to a real size");
                StringAssert.DoesNotContain("12345", view.resolution.valueText.text);
                StringAssert.Contains($"{settings.Width} × {settings.Height}", view.resolution.valueText.text);
            });
        }
    }
}
