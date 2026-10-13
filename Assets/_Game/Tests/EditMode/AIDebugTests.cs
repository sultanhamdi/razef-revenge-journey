using NUnit.Framework;
using Razef.AI;
using Razef.DebugTools;

namespace Razef.Tests
{
    public class AIDebugTests
    {
        static ActionScores ShooterExample()
        {
            var s = new ActionScores();
            s.Set(ActionId.Patrol, 0.15f);
            s.Set(ActionId.Shoot, 0.2f);
            s.Set(ActionId.TakeCover, 0.75f);
            s.Set(ActionId.Flee, 0.9f);
            return s;
        }

        [Test]
        public void FormatScores_TopThree_Sorted() =>
            Assert.AreEqual("Flee 0.90 · Cover 0.75 · Shoot 0.20", UtilityDebugFormat.FormatScores(ShooterExample(), 3));

        [Test]
        public void FormatPanel_Layout() =>
            Assert.AreEqual("State: TAKE COVER\nTarget: Last Known Pos\nFlee 0.90 · Cover 0.75 · Shoot 0.20",
                UtilityDebugFormat.FormatPanel("TAKE COVER", "Last Known Pos", ShooterExample()));

        [Test]
        public void FormatScores_UsesShortActionNames()
        {
            var s = new ActionScores();
            s.Set(ActionId.FlankPosition, 0.6f);
            s.Set(ActionId.Backstab, 0.95f);
            Assert.AreEqual("Backstab 0.95 · Flank 0.60", UtilityDebugFormat.FormatScores(s, 3));
        }

        // Review Focus 3: domain reload is off, so the static toggle must reset on entering Play Mode.
        [Test]
        public void ResetStatics_DisablesAndClearsSubscribers()
        {
            int calls = 0;
            AIDebugMode.Set(true);
            AIDebugMode.Changed += _ => calls++;
            AIDebugMode.ResetStatics();
            Assert.IsFalse(AIDebugMode.Enabled);
            AIDebugMode.Toggle();
            Assert.AreEqual(0, calls);
            Assert.IsTrue(AIDebugMode.Enabled);
            AIDebugMode.ResetStatics();
        }
    }
}
