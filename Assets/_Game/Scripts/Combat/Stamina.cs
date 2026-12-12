using UnityEngine;

namespace Razef.Combat
{
    /// <summary>The player's block stamina (spec 2026-12-11 §2). A blocked hit costs <see cref="CostPerDamage"/>× its raw
    /// damage; stamina refills at <see cref="Regen"/>/s once <see cref="RegenDelay"/> has passed since the last blocked
    /// hit, and never while blocking. A hit it can't pay for empties it and breaks the guard for <see cref="BreakLock"/> s.</summary>
    public class Stamina
    {
        public const float Max = 100f, Regen = 25f, RegenDelay = 1f, BreakLock = 1.5f, CostPerDamage = 1.5f;

        float delay, locked;

        public float Current { get; private set; } = Max;
        public float Percent => Current / Max;
        public bool Broken => locked > 0f;

        public bool TrySpend(float rawDamage)
        {
            float cost = Mathf.Max(0f, rawDamage) * CostPerDamage;
            delay = RegenDelay;
            if (cost > Current)
            {
                Current = 0f;
                locked = BreakLock;
                return false;
            }
            Current -= cost;
            return true;
        }

        public void Tick(float dt, bool blocking)
        {
            if (dt <= 0f) return;
            if (locked > 0f) locked = Mathf.Max(0f, locked - dt);
            if (blocking) return;
            if (delay > 0f)
            {
                delay -= dt;
                if (delay > 0f) return;
                dt = -delay;
                delay = 0f;
            }
            Current = Mathf.Min(Max, Current + Regen * dt);
        }

        public void Refill()
        {
            Current = Max;
            delay = 0f;
            locked = 0f;
        }
    }
}
