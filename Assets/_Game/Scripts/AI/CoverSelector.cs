using System;
using System.Collections.Generic;
using UnityEngine;

namespace Razef.AI
{
    public struct CoverCandidate
    {
        public Vector3 Position;
        public object ReservedBy;
    }

    public static class CoverSelector
    {
        /// <summary>Index of the hidden, free (or already ours) cover with the shortest finite path; -1 if none.</summary>
        public static int Select(IReadOnlyList<CoverCandidate> candidates, object requester,
            Func<Vector3, bool> isHidden, Func<Vector3, float> pathLength)
        {
            int best = -1;
            float bestLength = float.PositiveInfinity;
            for (int i = 0; i < candidates.Count; i++)
            {
                var c = candidates[i];
                if (c.ReservedBy != null && c.ReservedBy != requester) continue;
                if (!isHidden(c.Position)) continue;
                float length = pathLength(c.Position);
                if (float.IsInfinity(length) || float.IsNaN(length)) continue;
                if (length < bestLength) { best = i; bestLength = length; }
            }
            return best;
        }
    }
}
