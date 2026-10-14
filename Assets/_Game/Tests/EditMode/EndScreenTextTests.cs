using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class EndScreenTextTests
    {
        [Test]
        public void Lines_ExactlyAsSpec()
        {
            CollectionAssert.AreEqual(new[]
            {
                "Ramuan terakhir pun tak cukup, Razef.",
                "Matematika tidak memihakmu kali ini.",
                "Trade-off yang terlalu mahal.",
                "Grimoire ini menunggu pembaca berikutnya.",
            }, EndScreenText.GameOverLines);
            CollectionAssert.AreEqual(new[]
            {
                "Dendam Razef terbalaskan.",
                "Setiap persamaan telah terpecahkan.",
            }, EndScreenText.VictoryLines);
        }

        [Test]
        public void Pick_FromMatchingList()
        {
            for (int seed = 0; seed < 50; seed++)
            {
                CollectionAssert.Contains(EndScreenText.GameOverLines, EndScreenText.Pick(false, new System.Random(seed)));
                CollectionAssert.Contains(EndScreenText.VictoryLines, EndScreenText.Pick(true, new System.Random(seed)));
            }
        }
    }
}
