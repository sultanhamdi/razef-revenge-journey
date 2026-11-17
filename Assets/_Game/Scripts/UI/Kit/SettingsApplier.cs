using System.Collections.Generic;
using Razef.DebugTools;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>Turns <see cref="GameSettings"/> into engine state (screen, quality, master/music/effect volume).</summary>
    public static class SettingsApplier
    {
        /// <summary>The player's saved settings; defaults follow the current window and quality level.</summary>
        public static GameSettings LoadSaved()
        {
            var s = new GameSettings(new PlayerPrefsSettingsStore(), Screen.fullScreen, Screen.width, Screen.height,
                QualitySettings.GetQualityLevel());
            s.Load();
            return s;
        }

        public static void Apply(GameSettings s)
        {
#if !UNITY_WEBGL || UNITY_EDITOR
            if (!Application.isEditor)
            {
                var (w, h) = GameSettings.ResolveResolution(s.Width, s.Height, AvailableResolutions(), (Screen.width, Screen.height));
                if (w != Screen.width || h != Screen.height || s.Fullscreen != Screen.fullScreen)
                    Screen.SetResolution(w, h, s.Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
            }
#endif
            if (s.Quality < QualitySettings.names.Length && s.Quality != QualitySettings.GetQualityLevel())
                QualitySettings.SetQualityLevel(s.Quality, true);
            AudioListener.volume = s.MasterVolume;
            Razef.Audio.GameAudio.MusicVolume = s.MusicVolume;
            Razef.Audio.GameAudio.SfxVolume = s.SfxVolume;
            Razef.Core.CameraFollow.Sensitivity = Razef.Core.CameraMath.SensitivityMultiplier(s.LookSensitivity);
            Razef.Localization.Loc.Set(s.Language);
        }

        /// <summary>Turns the F1 overlay on when the player asked for it; never turns it off.</summary>
        public static void ApplyDebugOnStart(GameSettings s)
        {
            if (s.DebugOnStart) AIDebugMode.Set(true);
        }

        /// <summary><c>Screen.resolutions</c> without refresh-rate duplicates, smallest first.</summary>
        public static List<(int w, int h)> AvailableResolutions()
        {
            var list = new List<(int w, int h)>();
            foreach (var r in Screen.resolutions)
                if (!list.Contains((r.width, r.height))) list.Add((r.width, r.height));
            list.Sort((a, b) => a.w != b.w ? a.w.CompareTo(b.w) : a.h.CompareTo(b.h));
            return list;
        }
    }
}
