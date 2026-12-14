using UnityEngine;

namespace Razef.Audio
{
    /// <summary>Plays music and sound effects from anywhere. Music crossfades and keeps playing across scene loads; the
    /// Musik and Efek settings scale the two channels, Volume Utama scales everything (AudioListener).</summary>
    public static class GameAudio
    {
        const string LibraryResource = "AudioLibrary";
        public const float FadeSeconds = 1.2f;

        static AudioLibrary library;
        static AudioHost host;
        static readonly System.Random rng = new System.Random();

        public static AudioLibrary Library => library != null ? library : library = Resources.Load<AudioLibrary>(LibraryResource);

        /// <summary>Set from the saved settings by SettingsApplier.</summary>
        public static float MusicVolume { get; set; } = 1f;
        public static float SfxVolume { get; set; } = 1f;

        /// <summary>The last set asked to play, also outside Play mode (for tests).</summary>
        public static SoundSet LastPlayed { get; private set; }

        public static void Play(SoundSet set)
        {
            if (set == null) return;
            LastPlayed = set;
            var clip = set.Pick(rng);
            if (clip == null || !Application.isPlaying) return;
            float pitch = 1f + ((float)rng.NextDouble() * 2f - 1f) * set.pitchJitter;
            Host.PlayEffect(clip, set, pitch);
        }

        internal static void PlayCharge(SoundSet set, float pitch)
        {
            if (set == null) return;
            LastPlayed = set;
            var clip = set.Pick(rng);
            if (clip != null && Application.isPlaying) Host.PlayCharge(clip, set, pitch);
        }

        internal static void ReleaseCharge()
        {
            if (host != null) host.ReleaseCharge();
        }

        internal static void CancelCharge()
        {
            if (host != null) host.CancelCharge();
        }

        /// <summary>Crossfades to <paramref name="clip"/>; a clip that is already playing just keeps going.</summary>
        public static void PlayMusic(AudioClip clip, float volume)
        {
            if (Application.isPlaying) Host.PlayMusic(clip, volume);
        }

        public static void StopMusic() => PlayMusic(null, 0f);

        static AudioHost Host
        {
            get
            {
                if (host == null)
                {
                    var go = new GameObject("GameAudio");
                    Object.DontDestroyOnLoad(go);
                    host = go.AddComponent<AudioHost>();
                }
                return host;
            }
        }

        /// <summary>Domain reload is disabled on entering Play Mode, so statics survive between sessions; start clean.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            host = null;
            LastPlayed = null;
            MusicVolume = 1f;
            SfxVolume = 1f;
        }
    }
}
