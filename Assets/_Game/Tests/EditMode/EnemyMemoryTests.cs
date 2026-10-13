using NUnit.Framework;
using Razef.AI;
using UnityEngine;

namespace Razef.Tests
{
    public class EnemyMemoryTests
    {
        [Test]
        public void ForgetsAfterDuration()
        {
            var memory = new EnemyMemory();
            Assert.IsFalse(memory.HasMemory(0f, 8f));

            memory.Record(new Vector3(1, 0, 2), 0f);
            Assert.IsTrue(memory.HasMemory(7.9f, 8f));
            Assert.IsFalse(memory.HasMemory(8.1f, 8f));
            Assert.AreEqual(new Vector3(1, 0, 2), memory.LastKnownPosition);

            memory.Forget();
            Assert.IsFalse(memory.HasPosition);
            Assert.IsFalse(memory.HasMemory(1f, 8f));
        }
    }
}
