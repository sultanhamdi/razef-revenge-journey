using System;
using UnityEngine;

namespace Razef.Audio
{
    /// <summary>A few takes of one sound. Each play picks one (never the same take twice in a row) at a slightly
    /// different pitch, so a sound that repeats every second doesn't sound mechanical.</summary>
    [Serializable]
    public class SoundSet
    {
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1f)] public float volume = 1f;
        [Range(0f, 0.3f)] public float pitchJitter = 0.05f;

        [Tooltip("Playback window in source seconds. Zero end plays to the end.")]
        [Min(0f)] public float startSeconds, endSeconds;

        [NonSerialized] AudioClip last;

        public AudioClip Pick(System.Random rng)
        {
            if (clips == null || clips.Length == 0) return null;
            int lastIndex = Array.IndexOf(clips, last);
            if (clips.Length == 1 || lastIndex < 0) return last = clips[rng.Next(clips.Length)];
            int i = rng.Next(clips.Length - 1);
            return last = clips[i >= lastIndex ? i + 1 : i];
        }
    }
}
