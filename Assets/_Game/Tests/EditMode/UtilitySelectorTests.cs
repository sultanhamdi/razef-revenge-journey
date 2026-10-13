using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class UtilitySelectorTests
    {
        static ActionScores Scores(float chase, float attack)
        {
            var s = new ActionScores();
            s.Set(ActionId.Chase, chase);
            s.Set(ActionId.Attack, attack);
            return s;
        }

        [Test] public void Hysteresis_KeepsCurrent() =>
            Assert.AreEqual(ActionId.Chase, UtilitySelector.Pick(Scores(0.5f, 0.55f), ActionId.Chase, 0.1f));

        [Test] public void ClearWinner_Switches() =>
            Assert.AreEqual(ActionId.Attack, UtilitySelector.Pick(Scores(0.5f, 0.65f), ActionId.Chase, 0.1f));

        [Test] public void AllZero_Patrol() =>
            Assert.AreEqual(ActionId.Patrol, UtilitySelector.Pick(Scores(0f, 0f), ActionId.Chase, 0.1f));
    }
}
