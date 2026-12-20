using UnityEngine;

namespace Razef.Levels
{
    /// <summary>Turns the rings of the armillary sphere. Each ring is a child of the one outside it and turns about its
    /// own pivot pins, so the rings never cross. Uses scaled time, so it stops while the game is paused.</summary>
    public class ArmillarySpin : MonoBehaviour
    {
        [System.Serializable]
        public struct Ring
        {
            public Transform ring;
            [Tooltip("The line through the ring's pivot pins, in its own space.")] public Vector3 axis;
            public float degreesPerSecond;
        }

        public Ring[] rings = new Ring[0];

        void Update() => Advance(Time.deltaTime);

        public void Advance(float seconds)
        {
            foreach (var r in rings)
                if (r.ring != null) r.ring.Rotate(r.axis, r.degreesPerSecond * seconds, Space.Self);
        }
    }
}
