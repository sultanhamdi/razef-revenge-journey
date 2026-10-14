using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class MenuCursorTests
    {
        [Test]
        public void Move_WrapsBothWays()
        {
            var c = new MenuCursor(3, _ => true);
            c.Set(0);
            Assert.AreEqual(2, c.Move(-1));
            Assert.AreEqual(0, c.Move(+1));
        }

        [Test]
        public void Move_SkipsUnavailable()
        {
            var c = new MenuCursor(4, i => i != 1 && i != 2);
            c.Set(0);
            Assert.AreEqual(3, c.Move(+1));
            Assert.AreEqual(0, c.Move(+1));
        }

        [Test]
        public void First_SkipsLeadingUnavailable() => Assert.AreEqual(2, new MenuCursor(3, i => i == 2).First());

        [Test]
        public void NothingAvailable_IndexMinusOne()
        {
            var c = new MenuCursor(2, _ => false);
            Assert.AreEqual(-1, c.First());
            Assert.AreEqual(-1, c.Move(1));
            Assert.AreEqual(-1, c.Index);
        }

        [Test]
        public void Set_Unavailable_Ignored()
        {
            var c = new MenuCursor(3, i => i != 1);
            c.Set(0);
            c.Set(1);
            Assert.AreEqual(0, c.Index);
        }

        [Test]
        public void Move_FromNothingSelected_StartsAtFirstAvailable()
        {
            var c = new MenuCursor(3, i => i != 0);
            Assert.AreEqual(-1, c.Index);
            Assert.AreEqual(1, c.Move(+1));
        }

        [TestCase(0, 3, -1, 2)]
        [TestCase(2, 3, 1, 0)]
        [TestCase(1, 3, 1, 2)]
        public void OptionCycle_Wraps(int i, int n, int d, int expected) => Assert.AreEqual(expected, OptionCycle.Step(i, n, d));
    }
}
