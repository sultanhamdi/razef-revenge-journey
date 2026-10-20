using UnityEngine;

namespace Razef.Audio
{
    /// <summary>The AudioSources behind <see cref="GameAudio"/>: two music sources that crossfade and a ring of
    /// effect voices. Everything is 2D (the camera looks down on a small room) and runs on unscaled time, so the
    /// music keeps fading while the game is paused.</summary>
    public class AudioHost : MonoBehaviour
    {
        const int Voices = 12;

        AudioSource current, previous;
        float currentVolume, previousVolume;
        readonly MusicFader fader = new MusicFader(GameAudio.FadeSeconds);
        AudioSource[] voices;
        int nextVoice;

        void Awake()
        {
            current = Source(loop: true);
            previous = Source(loop: true);
            voices = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++) voices[i] = Source(loop: false);
        }

        AudioSource Source(bool loop)
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            return s;
        }

        public void PlayMusic(AudioClip clip, float volume)
        {
            if (clip != null && current.clip == clip)
            {
                currentVolume = volume;
                return;
            }
            (current, previous) = (previous, current);
            previousVolume = currentVolume;
            currentVolume = volume;
            current.clip = clip;
            if (clip != null) current.Play();
            else current.Stop();
            fader.Begin();
            Update();
        }

        public void PlayEffect(AudioClip clip, float volume, float pitch)
        {
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.pitch = pitch;
            voice.volume = GameAudio.SfxVolume;
            voice.PlayOneShot(clip, volume);
        }

        void Update()
        {
            fader.Tick(Time.unscaledDeltaTime);
            current.volume = currentVolume * fader.Incoming * GameAudio.MusicVolume;
            previous.volume = previousVolume * fader.Outgoing * GameAudio.MusicVolume;
            if (fader.Done && previous.isPlaying) previous.Stop();
        }
    }
}
