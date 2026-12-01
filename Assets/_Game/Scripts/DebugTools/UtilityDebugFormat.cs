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

        /// <summary>Squad line on the F1 billboard, e.g. "Squad: Pincer · Role: Anchor" (design doc §7.6).</summary>
        public static string FormatSquad(SquadTactic tactic, SquadRole role) => $"Squad: {tactic} · Role: {role}";

        /// <summary>DDA line on the F1 billboard, e.g. "DDA +0.35 · dmg x1.05 · lead 0.71".</summary>
        public static string FormatDifficulty(DifficultyModifiers d) =>
            string.Format(CultureInfo.InvariantCulture, "DDA {0:+0.00;-0.00;0.00} · dmg x{1:0.00} · lead {2:0.00}",
                d.Level, d.DamageScale, d.AimLead);

        public static string Name(ActionId id) => id switch
        {
            ActionId.TakeCover => "Cover",
            ActionId.FlankPosition => "Flank",
            _ => id.ToString(),
        };
    }
}
