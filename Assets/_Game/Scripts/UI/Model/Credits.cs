using System.Collections.Generic;

namespace Razef.UI
{
    /// <summary>Kredit page data (spec §5.5), exact as the team gave it.</summary>
    public static class Credits
    {
        public const string Course = "ETS Gim Cerdas";
        public const string FontCredit = "Font: Cinzel & Cormorant Garamond (SIL OFL)";

        public static readonly IReadOnlyList<(string Name, string Nrp)> Members = new[]
        {
            ("Sultan Hamdi Jailani Daulay", "5054241013"),
            ("Ferri Adi Prasetya", "5054241019"),
            ("Wijdan Razefi Al Hawwari", "5054241044"),
        };
    }
}
