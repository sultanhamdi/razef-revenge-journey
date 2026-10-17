using System.Collections.Generic;
using Razef.Localization;

namespace Razef.UI
{
    /// <summary>Epitaphs under GAME OVER / VICTORY (spec §5.4); one is picked at random per run end, shown in the
    /// current language.</summary>
    public static class EndScreenText
    {
        public static readonly IReadOnlyList<string> GameOverKeys = new[]
        {
            "epitaph.gameover.0", "epitaph.gameover.1", "epitaph.gameover.2", "epitaph.gameover.3",
        };

        public static readonly IReadOnlyList<string> VictoryKeys = new[] { "epitaph.victory.0", "epitaph.victory.1" };

        public static string PickKey(bool victory, System.Random rng)
        {
            var keys = victory ? VictoryKeys : GameOverKeys;
            return keys[rng.Next(keys.Count)];
        }

        public static string Pick(bool victory, System.Random rng) => Loc.T(PickKey(victory, rng));
    }
}
