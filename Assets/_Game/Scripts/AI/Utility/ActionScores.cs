using System;
using System.Collections.Generic;

namespace Razef.AI
{
    /// <summary>Scores for the actions one archetype considers; unset actions read as 0.</summary>
    public sealed class ActionScores
    {
        static readonly int Count = Enum.GetValues(typeof(ActionId)).Length;

        readonly float[] scores = new float[Count];
        readonly bool[] isSet = new bool[Count];
        readonly List<(ActionId id, float score)> entries = new List<(ActionId, float)>();
        bool dirty = true;

        public void Clear()
        {
            Array.Clear(scores, 0, Count);
            Array.Clear(isSet, 0, Count);
            dirty = true;
        }

        public void Set(ActionId id, float score)
        {
            scores[(int)id] = score;
            isSet[(int)id] = true;
            dirty = true;
        }

        public float Get(ActionId id) => scores[(int)id];

        /// <summary>The actions that were set, in <see cref="ActionId"/> order.</summary>
        public IReadOnlyList<(ActionId id, float score)> Entries
        {
            get
            {
                if (dirty)
                {
                    entries.Clear();
                    for (int i = 0; i < Count; i++)
                        if (isSet[i]) entries.Add(((ActionId)i, scores[i]));
                    dirty = false;
                }
                return entries;
            }
        }
    }
}
