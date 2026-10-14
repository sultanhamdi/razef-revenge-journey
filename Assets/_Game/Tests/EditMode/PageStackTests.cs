using System.Collections.Generic;
using NUnit.Framework;
using Razef.UI;

namespace Razef.Tests
{
    public class PageStackTests
    {
        [Test]
        public void PushPop_ReturnsToRoot_AndRootCannotPop()
        {
            var s = new PageStack<string>("home");
            var changes = new List<(string from, string to)>();
            s.Changed += (from, to) => changes.Add((from, to));

            s.Push("settings");
            Assert.AreEqual("settings", s.Top);
            Assert.AreEqual(2, s.Depth);

            Assert.IsTrue(s.Pop());
            Assert.AreEqual("home", s.Top);
            Assert.AreEqual(1, s.Depth);

            Assert.IsFalse(s.Pop());
            Assert.AreEqual("home", s.Top);

            CollectionAssert.AreEqual(new[] { ("home", "settings"), ("settings", "home") }, changes);
        }

        [Test]
        public void Reset_ReturnsToRoot_FiringOnceWhenDeep()
        {
            var s = new PageStack<string>("home");
            s.Push("a");
            s.Push("b");
            int fired = 0;
            s.Changed += (from, to) => { fired++; Assert.AreEqual("b", from); Assert.AreEqual("home", to); };
            s.Reset();
            Assert.AreEqual("home", s.Top);
            Assert.AreEqual(1, s.Depth);
            Assert.AreEqual(1, fired);

            s.Reset();
            Assert.AreEqual(1, fired, "Reset at the root does not fire");
        }
    }
}
