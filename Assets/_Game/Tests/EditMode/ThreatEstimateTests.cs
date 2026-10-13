using NUnit.Framework;
using Razef.Levels;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class ThreatEstimateTests
    {
        [Test]
        public void Level1() =>
            Assert.AreEqual("Threat Level: 3 Melee, 0 Ranged (3 Vanguard)", ThreatEstimate.Format(LoadLevel(1)));

        [Test]
        public void Level4() =>
            Assert.AreEqual("Threat Level: 4 Melee, 1 Ranged (2 Vanguard, 2 Flanker, 1 Shooter)", ThreatEstimate.Format(LoadLevel(4)));

        [Test]
        public void Level5() =>
            Assert.AreEqual("Threat Level: 3 Melee, 2 Ranged (2 Vanguard Elite, 1 Flanker, 2 Shooter)", ThreatEstimate.Format(LoadLevel(5)));
    }
}
