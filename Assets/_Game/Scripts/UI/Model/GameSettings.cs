using System.Collections.Generic;
using Razef.Localization;
using UnityEngine;

namespace Razef.UI
{
    public interface ISettingsStore
    {
        bool Has(string key);
        float GetFloat(string key, float fallback);
        int GetInt(string key, int fallback);
        void SetFloat(string key, float value);
        void SetInt(string key, int value);
        void Save();
    }

    /// <summary>In-memory store for tests.</summary>
    public class MemorySettingsStore : ISettingsStore
    {
        readonly Dictionary<string, float> floats = new Dictionary<string, float>();
        readonly Dictionary<string, int> ints = new Dictionary<string, int>();

        public bool Saved { get; private set; }

        public bool Has(string key) => floats.ContainsKey(key) || ints.ContainsKey(key);
        public float GetFloat(string key, float fallback) => floats.TryGetValue(key, out var v) ? v : fallback;
        public int GetInt(string key, int fallback) => ints.TryGetValue(key, out var v) ? v : fallback;
        public void SetFloat(string key, float value) => floats[key] = value;
        public void SetInt(string key, int value) => ints[key] = value;
        public void Save() => Saved = true;
    }

    public class PlayerPrefsSettingsStore : ISettingsStore
    {
        public bool Has(string key) => PlayerPrefs.HasKey(key);
        public float GetFloat(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);
        public int GetInt(string key, int fallback) => PlayerPrefs.GetInt(key, fallback);
        public void SetFloat(string key, float value) => PlayerPrefs.SetFloat(key, value);
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);
        public void Save() => PlayerPrefs.Save();
    }

    /// <summary>
    /// Player settings (spec §6): display, quality, three volumes, "AI Debug on start". Pure data; applying it to
    /// <c>Screen</c>/<c>QualitySettings</c>/<c>AudioListener</c> is <c>SettingsApplier</c>'s job.
    /// </summary>
    public class GameSettings
    {
        public const string KeyFullscreen = "razef.fullscreen";
        public const string KeyWidth = "razef.width";
        public const string KeyHeight = "razef.height";
        public const string KeyQuality = "razef.quality";
        public const string KeyMaster = "razef.vol.master";
        public const string KeyMusic = "razef.vol.music";
        public const string KeySfx = "razef.vol.sfx";
        public const string KeyDebugOnStart = "razef.debugOnStart";
        public const string KeyLanguage = "razef.language";
        public const string KeyLookSensitivity = "razef.lookSensitivity";

        public const float DefaultMaster = 0.8f, DefaultMusic = 0.7f, DefaultSfx = 0.8f;
        /// <summary>Slider position 50 % = 1× look speed (CameraMath.SensitivityMultiplier).</summary>
        public const float DefaultLookSensitivity = 0.5f;

        readonly ISettingsStore store;
        readonly bool defaultFullscreen;
        readonly int defaultWidth, defaultHeight, defaultQuality;

        float master = DefaultMaster, music = DefaultMusic, sfx = DefaultSfx, look = DefaultLookSensitivity;

        public bool Fullscreen { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public int Quality { get; set; }
        public float MasterVolume { get => master; set => master = Mathf.Clamp01(value); }
        public float MusicVolume { get => music; set => music = Mathf.Clamp01(value); }
        public float SfxVolume { get => sfx; set => sfx = Mathf.Clamp01(value); }
        /// <summary>Camera sensitivity slider, 0..1.</summary>
        public float LookSensitivity { get => look; set => look = Mathf.Clamp01(value); }
        public bool DebugOnStart { get; set; }
        public Language Language { get; set; } = Language.Id;

        public GameSettings(ISettingsStore store, bool defaultFullscreen, int defaultWidth, int defaultHeight, int defaultQuality)
        {
            this.store = store;
            this.defaultFullscreen = defaultFullscreen;
            this.defaultWidth = defaultWidth;
            this.defaultHeight = defaultHeight;
            this.defaultQuality = defaultQuality;
            Fullscreen = defaultFullscreen;
            Width = defaultWidth;
            Height = defaultHeight;
            Quality = defaultQuality;
        }

        public void Load()
        {
            Fullscreen = store.GetInt(KeyFullscreen, defaultFullscreen ? 1 : 0) != 0;
            int w = store.GetInt(KeyWidth, defaultWidth), h = store.GetInt(KeyHeight, defaultHeight);
            bool sizeValid = w > 0 && h > 0;
            Width = sizeValid ? w : defaultWidth;
            Height = sizeValid ? h : defaultHeight;
            int q = store.GetInt(KeyQuality, defaultQuality);
            Quality = q >= 0 ? q : defaultQuality;
            MasterVolume = store.GetFloat(KeyMaster, DefaultMaster);
            MusicVolume = store.GetFloat(KeyMusic, DefaultMusic);
            SfxVolume = store.GetFloat(KeySfx, DefaultSfx);
            LookSensitivity = store.GetFloat(KeyLookSensitivity, DefaultLookSensitivity);
            DebugOnStart = store.GetInt(KeyDebugOnStart, 0) != 0;
            int lang = store.GetInt(KeyLanguage, (int)Language.Id);
            Language = System.Enum.IsDefined(typeof(Language), lang) ? (Language)lang : Language.Id;
        }

        public void Save()
        {
            store.SetInt(KeyFullscreen, Fullscreen ? 1 : 0);
            store.SetInt(KeyWidth, Width);
            store.SetInt(KeyHeight, Height);
            store.SetInt(KeyQuality, Quality);
            store.SetFloat(KeyMaster, MasterVolume);
            store.SetFloat(KeyMusic, MusicVolume);
            store.SetFloat(KeySfx, SfxVolume);
            store.SetFloat(KeyLookSensitivity, LookSensitivity);
            store.SetInt(KeyDebugOnStart, DebugOnStart ? 1 : 0);
            store.SetInt(KeyLanguage, (int)Language);
            store.Save();
        }

        /// <summary>The saved size if the display still offers it, otherwise <paramref name="current"/>
        /// (e.g. the game moved to a smaller monitor).</summary>
        public static (int w, int h) ResolveResolution(int w, int h, IReadOnlyList<(int w, int h)> available, (int w, int h) current)
        {
            if (available != null)
                foreach (var r in available)
                    if (r.w == w && r.h == h) return (w, h);
            return current;
        }
    }
}
