using System.Globalization;
using System.Linq;
using Razef.AI;

namespace Razef.DebugTools
{
    /// <summary>Text shown above each enemy in AI Debug Mode (design doc §9).</summary>
    public static class UtilityDebugFormat
    {
        public static string FormatScores(ActionScores scores, int top) =>
            string.Join(" · ", scores.Entries
                .OrderByDescending(e => e.score)
                .Take(top)
                .Select(e => $"{Name(e.id)} {e.score.ToString("0.00", CultureInfo.InvariantCulture)}"));

        public static string FormatPanel(string state, string target, ActionScores scores) =>
            $"State: {state}\nTarget: {target}\n{FormatScores(scores, 3)}";

        public static string Name(ActionId id) => id switch
        {
            ActionId.TakeCover => "Cover",
            ActionId.FlankPosition => "Flank",
            _ => id.ToString(),
        };
    }
}
