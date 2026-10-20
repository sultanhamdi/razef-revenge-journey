using UnityEngine;

namespace Razef.Audio
{
    /// <summary>Linear crossfade weights: the incoming track rises from 0 to 1 while the outgoing one falls.</summary>
    public class MusicFader
    {
        readonly float duration;
        float elapsed;

        public MusicFader(float duration) => this.duration = duration;

        public float Incoming { get; private set; } = 1f;
        public float Outgoing => 1f - Incoming;
        public bool Done => Incoming >= 1f;

        public void Begin()
        {
            elapsed = 0f;
            Incoming = duration > 0f ? 0f : 1f;
        }

        public void Tick(float dt)
        {
            if (Done) return;
            elapsed += dt;
            Incoming = Mathf.Clamp01(elapsed / duration);
        }
    }
}
