using System;
using UnityEngine;

namespace Razef.DebugTools
{
    /// <summary>Global F1 toggle for the AI debug visualisation (design doc §9).</summary>
    public static class AIDebugMode
    {
        public static bool Enabled { get; private set; }
        public static event Action<bool> Changed;

        public static void Toggle() => Set(!Enabled);

        public static void Set(bool enabled)
        {
            if (Enabled == enabled) return;
            Enabled = enabled;
            Changed?.Invoke(enabled);
        }

        /// <summary>Domain reload is disabled on entering Play Mode, so statics survive between sessions; start clean.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        internal static void ResetStatics()
        {
            Enabled = false;
            Changed = null;
        }
    }
}
