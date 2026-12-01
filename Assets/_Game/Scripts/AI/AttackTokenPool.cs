using System.Collections.Generic;

namespace Razef.AI
{
    /// <summary>Limits how many melee enemies attack at once (design doc §7.4). After a holder releases its token the
    /// pool stays closed to new attackers for <see cref="Gap"/> seconds, so the squad strikes in turns (§7.5 rhythm).</summary>
    public sealed class AttackTokenPool
    {
        readonly int max;
        readonly HashSet<object> holders = new HashSet<object>();
        float closedUntil = float.NegativeInfinity;

        public AttackTokenPool(int max) { this.max = max; }

        public int HolderCount => holders.Count;
        public float Gap { get; set; }

        public bool Holds(object who) => holders.Contains(who);

        public bool CanAcquire(object who) => holders.Contains(who) || holders.Count < max;

        public bool CanAcquire(object who, float now) => holders.Contains(who) || (holders.Count < max && now >= closedUntil);

        public bool Request(object who)
        {
            if (holders.Contains(who)) return true;
            if (holders.Count >= max) return false;
            holders.Add(who);
            return true;
        }

        public bool Request(object who, float now) => CanAcquire(who, now) && Request(who);

        public void Release(object who) => holders.Remove(who);

        /// <summary>Release after an attack: new attackers wait <see cref="Gap"/> seconds.</summary>
        public void Release(object who, float now)
        {
            if (holders.Remove(who) && Gap > 0f) closedUntil = now + Gap;
        }
    }
}
