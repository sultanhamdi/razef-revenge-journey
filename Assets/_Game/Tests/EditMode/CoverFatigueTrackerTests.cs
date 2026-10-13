using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class CoverFatigueTrackerTests
    {
        static CoverFatigueTracker Run(params (bool inCover, float from, float to)[] spans)
        {
            var tracker = new CoverFatigueTracker(2.5f, 2.0f);
            foreach (var (inCover, from, to) in spans)
                for (float t = from; t <= to + 1e-4f; t += 0.1f) tracker.Update(inCover, t);
            return tracker;
        }

        [Test]
        public void NotFatigued_Before2_5s() => Assert.IsFalse(Run((true, 0f, 2.4f)).Fatigued);

        [Test]
        public void Fatigued_At2_5s() => Assert.IsTrue(Run((true, 0f, 2.5f)).Fatigued);

        [Test]
        public void StaysFatigued_2sAfterLeaving()
        {
            var tracker = Run((true, 0f, 3.0f));
            tracker.Update(false, 4.9f);
            Assert.IsTrue(tracker.Fatigued);
            tracker.Update(false, 5.1f);
            Assert.IsFalse(tracker.Fatigued);
        }

        [Test]
        public void ShortStint_NeverFatigued()
        {
            var tracker = new CoverFatigueTracker(2.5f, 2.0f);
            bool ever = false;
            void Span(bool c, float a, float b) { for (float t = a; t <= b + 1e-4f; t += 0.1f) { tracker.Update(c, t); ever |= tracker.Fatigued; } }
            Span(true, 0f, 1f);
            Span(false, 1.1f, 2f);
            Span(true, 2.1f, 3f);
            Assert.IsFalse(ever);
        }
    }
}
