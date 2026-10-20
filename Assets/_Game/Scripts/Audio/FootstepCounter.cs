namespace Razef.Audio
{
    /// <summary>One footstep per <c>stride</c> of distance walked. Stopping restarts the stride, so a tap of WASD
    /// doesn't click.</summary>
    public class FootstepCounter
    {
        readonly float stride;
        float walked;

        public FootstepCounter(float stride) => this.stride = stride;

        /// <summary>True when this move completes a stride.</summary>
        public bool Advance(float distance)
        {
            walked += distance;
            if (walked < stride) return false;
            walked -= stride;
            return true;
        }

        public void Stop() => walked = 0f;
    }
}
