using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class FlankerScorerTests
    {
        static readonly UtilityTuning T = new UtilityTuning();

        static ActionScores Score(UtilityContext c)
        {
            var s = new ActionScores();
            new FlankerScorer().Score(c, T, s);
            return s;
        }

        [Test]
        public void Aware_Flank06() =>
            Assert.AreEqual(0.6f, Score(new UtilityContext { IsAware = true, CanSeePlayer = true }).Get(ActionId.FlankPosition), 1e-4f);

        [Test]
        public void Behind_InRange_Ready_Token_Backstab095() =>
            Assert.AreEqual(0.95f, Score(new UtilityContext
            {
                IsAware = true, CanSeePlayer = true, InAttackRange = true, IsBehindPlayer = true, AttackReady = true, HasAttackToken = true,
            }).Get(ActionId.Backstab), 1e-4f);

        [Test]
        public void NotBehind_Backstab0() =>
            Assert.AreEqual(0f, Score(new UtilityContext
            {
                IsAware = true, CanSeePlayer = true, InAttackRange = true, IsBehindPlayer = false, AttackReady = true, HasAttackToken = true,
            }).Get(ActionId.Backstab));
    }
}
