using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class CreditsTests
    {
        [Test]
        public void Members_ExactlyAsSpec()
        {
            Assert.AreEqual(3, Credits.Members.Count);
            Assert.AreEqual(("Sultan Hamdi Jailani Daulay", "5054241013"), Credits.Members[0]);
            Assert.AreEqual(("Ferri Adi Prasetya", "5054241019"), Credits.Members[1]);
            Assert.AreEqual(("Wijdan Razefi Al Hawwari", "5054241044"), Credits.Members[2]);
            Assert.AreEqual("ETS Gim Cerdas", Credits.Course);
            Assert.AreEqual("Font: Cinzel & Cormorant Garamond (SIL OFL)", Credits.FontCredit);
        }
    }
}
