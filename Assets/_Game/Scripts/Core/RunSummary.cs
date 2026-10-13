using System.Collections.Generic;
using Razef.Progression;

namespace Razef.Core
{
    /// <summary>What the Safe Room altar / MathGate panel shows.</summary>
    public struct ChoiceRequest
    {
        public string Title;
        public string Threat;
        public IReadOnlyList<ChoiceOption> Options;
    }

    /// <summary>End-of-run stats for the Victory / Game Over screen (design doc §8).</summary>
    public struct RunSummary
    {
        public float PlayTime;
        public int Kills;
        public string WeaponName;
        public string[] BuffNames;
        public bool BareHandRun;
        public bool Victory;
    }
}
