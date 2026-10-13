using System.Collections.Generic;

namespace Razef.AI
{
    /// <summary>Gives each Flanker a side of the player (+1 right, -1 left), balancing the two sides so a pair of
    /// Flankers pincers the player from opposite sides (design doc §7.4).</summary>
    public sealed class FlankSlotAllocator
    {
        readonly Dictionary<object, int> sides = new Dictionary<object, int>();

        public int Assign(object who)
        {
            if (sides.TryGetValue(who, out int side)) return side;
            int right = 0, left = 0;
            foreach (var s in sides.Values) { if (s > 0) right++; else left++; }
            side = right <= left ? +1 : -1;
            sides[who] = side;
            return side;
        }

        public void Release(object who) => sides.Remove(who);
    }
}
