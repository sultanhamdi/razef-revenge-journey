using NUnit.Framework;
using Razef.Audio;

namespace Razef.Tests
{
    /// <summary>Review minor: footsteps follow the same "really in the air" filter as the animation, so a one-frame step
    /// off a PCG floor seam doesn't reset the stride and drop a step.</summary>
    public class FootstepTests
    {
        [Test]
        public void Steps_PauseOnlyForRealAirTime()
        {
            Assert.IsTrue(GameSounds.Walking(false, false, -2f, 0.02f, 5f), "one frame off a seam: still walking");
            Assert.IsFalse(GameSounds.Walking(false, false, -5f, 0.2f, 5f), "falling");
            Assert.IsFalse(GameSounds.Walking(true, true, 0f, 0f, 20f), "dodging");
            Assert.IsFalse(GameSounds.Walking(false, true, 0f, 0f, 0f), "standing");
            Assert.IsTrue(GameSounds.Walking(false, true, -2f, 0f, 5f), "running");
        }
    }
}
