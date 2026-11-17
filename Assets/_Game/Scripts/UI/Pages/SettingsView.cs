using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Localization;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>
    /// "Pengaturan" page (spec §5.5). Every change is written to the bound <see cref="GameSettings"/>, saved and
    /// applied at once. Layar penuh and Resolusi are hidden on WebGL (the browser owns the canvas size).
    /// </summary>
    public class SettingsView : MenuPageView
    {
        static string[] LanguageOptions => new[] { Loc.T("settings.lang.id"), Loc.T("settings.lang.en") };
        static string[] FullscreenOptions => new[] { Loc.T("settings.windowed"), Loc.T("settings.fullscreen") };
        static string[] OnOffOptions => new[] { Loc.T("settings.off"), Loc.T("settings.on") };

        public MenuStepperItem language;
        public MenuStepperItem fullscreen;
        public MenuStepperItem resolution;
        public MenuStepperItem quality;
        public MenuSliderItem master;
        public MenuSliderItem music;
        public MenuSliderItem sfx;
        public MenuSliderItem lookSensitivity;
        public MenuStepperItem debugOnStart;

        GameSettings settings;
        Action<GameSettings> apply;
        List<(int w, int h)> resolutions = new List<(int w, int h)>();
        bool rowsWired;

        /// <summary>Shows <paramref name="s"/> and writes changes back to it. <paramref name="applyChanges"/> defaults to
        /// <see cref="SettingsApplier.Apply"/> (tests pass their own so they don't touch the engine).</summary>
        public void Bind(GameSettings s, Action<GameSettings> applyChanges = null)
        {
            settings = s;
            apply = applyChanges ?? SettingsApplier.Apply;
            WireBack();
            WireRows();

#if UNITY_WEBGL && !UNITY_EDITOR
            fullscreen.gameObject.SetActive(false);
            resolution.gameObject.SetActive(false);
#endif
            language.SetOptions(LanguageOptions, (int)s.Language);
            fullscreen.SetOptions(FullscreenOptions, s.Fullscreen ? 1 : 0);

            // Same fallback SettingsApplier.Apply uses: a saved size this display no longer offers (other monitor) shows
            // and keeps the size the game actually runs at, not the stale one.
            resolutions = SettingsApplier.AvailableResolutions();
            (s.Width, s.Height) = GameSettings.ResolveResolution(s.Width, s.Height, resolutions, (Screen.width, Screen.height));
            if (!resolutions.Contains((s.Width, s.Height))) resolutions.Add((s.Width, s.Height));
            resolution.SetOptions(resolutions.Select(r => $"{r.w} × {r.h}").ToList(), resolutions.IndexOf((s.Width, s.Height)));

            var names = QualitySettings.names;
            quality.SetOptions(names, Mathf.Clamp(s.Quality, 0, Mathf.Max(0, names.Length - 1)));

            master.Value = s.MasterVolume;
            music.Value = s.MusicVolume;
            sfx.Value = s.SfxVolume;
            lookSensitivity.Value = s.LookSensitivity;
            debugOnStart.SetOptions(OnOffOptions, s.DebugOnStart ? 1 : 0);
            if (menu != null) menu.Refresh();
        }

        void OnEnable()
        {
            Loc.Changed += Relabel;
            Relabel();
        }

        void OnDisable() => Loc.Changed -= Relabel;

        /// <summary>Re-renders the option words (Jendela/Windowed, Mati/Off, Indonesia/English) keeping each row's index.
        /// The row labels are <see cref="LocalizedText"/> and follow on their own.</summary>
        public void Relabel()
        {
            if (settings == null) return;
            language.SetOptions(LanguageOptions, language.Index);
            fullscreen.SetOptions(FullscreenOptions, fullscreen.Index);
            debugOnStart.SetOptions(OnOffOptions, debugOnStart.Index);
        }

        void WireRows()
        {
            if (rowsWired) return;
            rowsWired = true;
            language.Changed += i =>
            {
                Commit(s => s.Language = (Language)i);
                Loc.Set((Language)i); // switch even when the injected apply doesn't touch Loc
                Relabel();
            };
            fullscreen.Changed += i => Commit(s => s.Fullscreen = i == 1);
            resolution.Changed += i => Commit(s => { s.Width = resolutions[i].w; s.Height = resolutions[i].h; });
            quality.Changed += i => Commit(s => s.Quality = i);
            master.Changed += v => Commit(s => s.MasterVolume = v);
            music.Changed += v => Commit(s => s.MusicVolume = v);
            sfx.Changed += v => Commit(s => s.SfxVolume = v);
            lookSensitivity.Changed += v => Commit(s => s.LookSensitivity = v);
            debugOnStart.Changed += i => Commit(s => s.DebugOnStart = i == 1);
        }

        void Commit(Action<GameSettings> change)
        {
            if (settings == null) return;
            change(settings);
            settings.Save();
            apply?.Invoke(settings);
        }
    }
}
