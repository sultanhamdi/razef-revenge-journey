using System.Collections.Generic;

namespace Razef.AI
{
    /// <summary>Limits how many melee enemies attack at once (design doc §7.4).</summary>
    public sealed class AttackTokenPool
    {
        readonly int max;
        readonly HashSet<object> holders = new HashSet<object>();

        public AttackTokenPool(int max) { this.max = max; }

        public int HolderCount => holders.Count;

        public bool Holds(object who) => holders.Contains(who);

        public bool CanAcquire(object who) => holders.Contains(who) || holders.Count < max;

        public bool Request(object who)
        {
            if (holders.Contains(who)) return true;
            if (holders.Count >= max) return false;
            holders.Add(who);
            return true;
        }

        public void Release(object who) => holders.Remove(who);
    }
}
