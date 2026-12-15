using UnityEngine;

namespace Razef.Audio
{
    /// <summary>The AudioSources behind <see cref="GameAudio"/>: two music sources that crossfade and a ring of
    /// effect voices. Everything is 2D (the camera stays just behind the player in small rooms) and runs on unscaled time, so the
    /// music keeps fading while the game is paused.</summary>
    public class AudioHost : MonoBehaviour
    {
        const int Voices = 12;

        AudioSource current, previous, charge;
        float currentVolume, previousVolume;
        readonly MusicFader fader = new MusicFader(GameAudio.FadeSeconds);
        AudioSource[] voices;
        readonly AudioSource[] impacts = new AudioSource[8];
        float chargeFade;
        int nextImpact;
        int nextVoice;

        void Awake()
        {
            current = Source(loop: true);
            previous = Source(loop: true);
            charge = Source(loop: false);
            for (int i = 0; i < impacts.Length; i++) impacts[i] = Source(loop: false);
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

        public void PlayEffect(AudioClip clip, SoundSet set, float pitch)
        {
            if (set.startSeconds > 0f || set.endSeconds > 0f)
            {
                PlayWindow(impacts[nextImpact], clip, set, pitch);
                nextImpact = (nextImpact + 1) % impacts.Length;
                return;
            }
            var voice = voices[nextVoice];
            nextVoice = (nextVoice + 1) % Voices;
            voice.pitch = pitch;
            voice.volume = GameAudio.SfxVolume;
            voice.PlayOneShot(clip, set.volume);
        }

        public void PlayCharge(AudioClip clip, SoundSet set, float pitch)
        {
            chargeFade = 0f;
            PlayWindow(charge, clip, set, pitch);
        }

        public void ReleaseCharge() => chargeFade = charge.volume / 0.16f;
        public void CancelCharge() => charge.Stop();

        // Skip silence without changing source files. Schedule the cut in real time even at a different pitch.
        static void PlayWindow(AudioSource voice, AudioClip clip, SoundSet set, float pitch)
        {
            voice.Stop();
            voice.clip = clip;
            voice.pitch = pitch;
            voice.volume = GameAudio.SfxVolume * set.volume;
            float start = set.startSeconds < clip.length ? set.startSeconds : 0f;
            voice.timeSamples = Mathf.RoundToInt(start * clip.frequency);
            voice.Play();
            if (set.endSeconds > start && set.endSeconds < clip.length)
                voice.SetScheduledEndTime(AudioSettings.dspTime + (set.endSeconds - start) / pitch);
        }

        void Update()
        {
            if (chargeFade > 0f)
            {
                charge.volume = Mathf.MoveTowards(charge.volume, 0f, chargeFade * Time.unscaledDeltaTime);
                if (charge.volume <= 0f)
                {
                    charge.Stop();
                    chargeFade = 0f;
                }
            }
            fader.Tick(Time.unscaledDeltaTime);
            current.volume = currentVolume * fader.Incoming * GameAudio.MusicVolume;
            previous.volume = previousVolume * fader.Outgoing * GameAudio.MusicVolume;
            if (fader.Done && previous.isPlaying) previous.Stop();
        }
    }
}
