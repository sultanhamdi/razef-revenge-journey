using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class GameSettingsTests
    {
        static GameSettings Make(ISettingsStore store) => new GameSettings(store, true, 1920, 1080, 2);

        [Test]
        public void Defaults()
        {
            var s = Make(new MemorySettingsStore());
            s.Load();
            Assert.IsTrue(s.Fullscreen);
            Assert.AreEqual(1920, s.Width);
            Assert.AreEqual(1080, s.Height);
            Assert.AreEqual(2, s.Quality);
            Assert.AreEqual(0.8f, s.MasterVolume, 1e-5f);
            Assert.AreEqual(0.7f, s.MusicVolume, 1e-5f);
            Assert.AreEqual(0.8f, s.SfxVolume, 1e-5f);
            Assert.IsFalse(s.DebugOnStart);
        }

        /// <summary>Spec 2026-11-17 §3.6: camera sensitivity slider, default 50 % (= 1×).</summary>
        [Test]
        public void LookSensitivity_DefaultsToHalf()
        {
            var s = Make(new MemorySettingsStore());
            s.Load();
            Assert.AreEqual(0.5f, s.LookSensitivity, 1e-5f);
        }

        [Test]
        public void LookSensitivity_RoundTripsAndClamps()
        {
            var store = new MemorySettingsStore();
            var s = Make(store);
            s.LookSensitivity = 1.7f;
            Assert.AreEqual(1f, s.LookSensitivity);
            s.LookSensitivity = 0.3f;
            s.Save();
            Assert.IsTrue(store.Has("razef.lookSensitivity"));
            var loaded = Make(store);
            loaded.Load();
            Assert.AreEqual(0.3f, loaded.LookSensitivity, 1e-5f);
        }

        [Test]
        public void Volume_Clamped()
        {
            var s = Make(new MemorySettingsStore());
            s.MasterVolume = 1.7f;
            s.SfxVolume = -0.2f;
            s.MusicVolume = 0.35f;
            Assert.AreEqual(1f, s.MasterVolume);
            Assert.AreEqual(0f, s.SfxVolume);
            Assert.AreEqual(0.35f, s.MusicVolume, 1e-5f);
        }

        [Test]
        public void SaveLoad_RoundTrips()
        {
            var store = new MemorySettingsStore();
            var a = Make(store);
            a.Fullscreen = false;
            a.Width = 1280;
            a.Height = 720;
            a.Quality = 0;
            a.MasterVolume = 0.5f;
            a.MusicVolume = 0.25f;
            a.SfxVolume = 1f;
            a.DebugOnStart = true;
            a.Save();
            Assert.IsTrue(store.Saved);

            var b = Make(store);
            b.Load();
            Assert.IsFalse(b.Fullscreen);
            Assert.AreEqual(1280, b.Width);
            Assert.AreEqual(720, b.Height);
            Assert.AreEqual(0, b.Quality);
            Assert.AreEqual(0.5f, b.MasterVolume, 1e-5f);
            Assert.AreEqual(0.25f, b.MusicVolume, 1e-5f);
            Assert.AreEqual(1f, b.SfxVolume, 1e-5f);
            Assert.IsTrue(b.DebugOnStart);
        }

        [Test]
        public void Load_InvalidValues_FallBackToDefaults()
        {
            var store = new MemorySettingsStore();
            store.SetInt(GameSettings.KeyQuality, -3);
            store.SetInt(GameSettings.KeyWidth, 0);
            store.SetInt(GameSettings.KeyHeight, 900);
            store.SetFloat(GameSettings.KeyMaster, 4f);
            var s = Make(store);
            s.Load();
            Assert.AreEqual(2, s.Quality);
            Assert.AreEqual(1920, s.Width);
            Assert.AreEqual(1080, s.Height, "width and height fall back together");
            Assert.AreEqual(1f, s.MasterVolume, "out-of-range volume is clamped on load");
        }

        [Test]
        public void ResolveResolution_UnavailableFallsBackToCurrent()
        {
            var available = new[] { (1920, 1080), (1280, 720) };
            Assert.AreEqual((1920, 1080), GameSettings.ResolveResolution(2560, 1440, available, (1920, 1080)));
            Assert.AreEqual((1280, 720), GameSettings.ResolveResolution(1280, 720, available, (1920, 1080)));
        }

        [Test]
        public void Language_DefaultsToId_RoundTrips_InvalidFallsBack()
        {
            var store = new MemorySettingsStore();
            var a = Make(store);
            a.Load();
            Assert.AreEqual(Razef.Localization.Language.Id, a.Language);
            a.Language = Razef.Localization.Language.En;
            a.Save();
            var b = Make(store);
            b.Load();
            Assert.AreEqual(Razef.Localization.Language.En, b.Language);
            Assert.AreEqual("razef.language", GameSettings.KeyLanguage);

            store.SetInt(GameSettings.KeyLanguage, 7);
            var c = Make(store);
            c.Load();
            Assert.AreEqual(Razef.Localization.Language.Id, c.Language);
        }

        [Test]
        public void Keys_AreNamespaced()
        {
            Assert.AreEqual("razef.fullscreen", GameSettings.KeyFullscreen);
            Assert.AreEqual("razef.width", GameSettings.KeyWidth);
            Assert.AreEqual("razef.height", GameSettings.KeyHeight);
            Assert.AreEqual("razef.quality", GameSettings.KeyQuality);
            Assert.AreEqual("razef.vol.master", GameSettings.KeyMaster);
            Assert.AreEqual("razef.vol.music", GameSettings.KeyMusic);
            Assert.AreEqual("razef.vol.sfx", GameSettings.KeySfx);
            Assert.AreEqual("razef.debugOnStart", GameSettings.KeyDebugOnStart);
        }
    }
}
