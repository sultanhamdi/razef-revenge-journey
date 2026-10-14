using System.Collections.Generic;

namespace Razef.UI
{
    /// <summary>Epitaphs under GAME OVER / VICTORY (spec §5.4); one is picked at random per run end.</summary>
    public static class EndScreenText
    {
        public static readonly IReadOnlyList<string> GameOverLines = new[]
        {
            "Ramuan terakhir pun tak cukup, Razef.",
            "Matematika tidak memihakmu kali ini.",
            "Trade-off yang terlalu mahal.",
            "Grimoire ini menunggu pembaca berikutnya.",
        };

        public static readonly IReadOnlyList<string> VictoryLines = new[]
        {
            "Dendam Razef terbalaskan.",
            "Setiap persamaan telah terpecahkan.",
        };

        public static string Pick(bool victory, System.Random rng)
        {
            var lines = victory ? VictoryLines : GameOverLines;
            return lines[rng.Next(lines.Count)];
        }
    }
}
