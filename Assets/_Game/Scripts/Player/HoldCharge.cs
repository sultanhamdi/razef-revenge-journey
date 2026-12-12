using UnityEngine;

namespace Razef.Player
{
    /// <summary>An attack held back while its button is down (spec 2026-12-12 ciri khas): the bow's draw
    /// (<see cref="BowShot"/>) and the hammer's charge (<see cref="HammerCharge"/>). Fills in a fixed time, then holds.</summary>
    public class HoldCharge
    {
        readonly float fullTime;

        public HoldCharge(float fullTime) => this.fullTime = fullTime;

        public bool Drawing { get; private set; }
        /// <summary>0..1 while held, 0 otherwise.</summary>
        public float Draw { get; private set; }

        public void Begin()
        {
            Drawing = true;
            Draw = 0f;
        }

        public void Tick(float dt)
        {
            if (Drawing) Draw = Mathf.Min(1f, Draw + Mathf.Max(0f, dt) / fullTime);
        }

        /// <summary>Lets go: returns how far it was filled.</summary>
        public float Release()
        {
            float draw = Draw;
            Drawing = false;
            Draw = 0f;
            return draw;
        }

        /// <summary>Drops it without an attack (dodge, block, swap, death, pause); true if there was one.</summary>
        public bool Cancel()
        {
            if (!Drawing) return false;
            Drawing = false;
            Draw = 0f;
            return true;
        }
    }
}
