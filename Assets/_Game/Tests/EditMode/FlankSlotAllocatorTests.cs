using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class FlankSlotAllocatorTests
    {
        readonly object a = new object(), b = new object(), c = new object();

        [Test]
        public void Alternates()
        {
            var slots = new FlankSlotAllocator();
            Assert.AreEqual(+1, slots.Assign(a));
            Assert.AreEqual(-1, slots.Assign(b));
            Assert.AreEqual(+1, slots.Assign(c));
        }

        [Test]
        public void Idempotent()
        {
            var slots = new FlankSlotAllocator();
            Assert.AreEqual(+1, slots.Assign(a));
            Assert.AreEqual(+1, slots.Assign(a));
            Assert.AreEqual(-1, slots.Assign(b));
        }

        [Test]
        public void Release_FreesSide()
        {
            var slots = new FlankSlotAllocator();
            slots.Assign(a);
            slots.Assign(b);
            slots.Release(a);
            Assert.AreEqual(+1, slots.Assign(c));
        }
    }
}
