using System.Linq;
using NUnit.Framework;
using Razef.Localization;
using Razef.UI;

namespace Razef.Tests
{
    public class EndScreenTextTests
    {
        [TearDown]
        public void TearDown() => Loc.Set(Language.Id);

        static string[] Lines(System.Collections.Generic.IReadOnlyList<string> keys) => keys.Select(Loc.T).ToArray();

        [Test]
        public void Lines_ExactlyAsSpec_Id()
        {
            Loc.Set(Language.Id);
            CollectionAssert.AreEqual(new[]
            {
                "Ramuan terakhir pun tak cukup, Razef.",
                "Matematika tidak memihakmu kali ini.",
                "Trade-off yang terlalu mahal.",
                "Grimoire ini menunggu pembaca berikutnya.",
            }, Lines(EndScreenText.GameOverKeys));
            CollectionAssert.AreEqual(new[] { "Dendam Razef terbalaskan.", "Setiap persamaan telah terpecahkan." }, Lines(EndScreenText.VictoryKeys));
        }

        [Test]
        public void Lines_ExactlyAsSpec_En()
        {
            Loc.Set(Language.En);
            CollectionAssert.AreEqual(new[]
            {
                "Even the last potion wasn't enough, Razef.",
                "The math wasn't on your side this time.",
                "A trade-off too costly.",
                "This grimoire awaits its next reader.",
            }, Lines(EndScreenText.GameOverKeys));
            CollectionAssert.AreEqual(new[] { "Razef's revenge is complete.", "Every equation has been solved." }, Lines(EndScreenText.VictoryKeys));
        }

        [Test]
        public void Pick_FromMatchingList_InCurrentLanguage()
        {
            foreach (var lang in new[] { Language.Id, Language.En })
            {
                Loc.Set(lang);
                for (int seed = 0; seed < 50; seed++)
                {
                    CollectionAssert.Contains(Lines(EndScreenText.GameOverKeys), EndScreenText.Pick(false, new System.Random(seed)));
                    CollectionAssert.Contains(Lines(EndScreenText.VictoryKeys), EndScreenText.Pick(true, new System.Random(seed)));
                }
            }
        }
    }
}
