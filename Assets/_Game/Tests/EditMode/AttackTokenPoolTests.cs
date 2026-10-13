using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class AttackTokenPoolTests
    {
        [Test]
        public void MaxTwoHolders()
        {
            object a = new object(), b = new object(), c = new object();
            var pool = new AttackTokenPool(2);

            Assert.IsTrue(pool.Request(a));
            Assert.IsTrue(pool.Request(b));
            Assert.IsFalse(pool.CanAcquire(c));
            Assert.IsFalse(pool.Request(c));

            Assert.IsTrue(pool.Request(a), "re-request by a holder succeeds");
            Assert.IsFalse(pool.Request(c), "re-request did not consume a slot");

            pool.Release(a);
            Assert.IsFalse(pool.Holds(a));
            Assert.IsTrue(pool.Request(c));
            Assert.IsTrue(pool.Holds(c));
        }
    }
}
