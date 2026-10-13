using Razef.Core;
using UnityEngine;

namespace Razef.Levels
{
    /// <summary>A spot next to an obstacle where a Shooter can hide (design doc §7.3).</summary>
    public class CoverPoint : MonoBehaviour
    {
        public const float ChestHeight = 1f;

        public object ReservedBy { get; set; }

        public Vector3 Position => transform.position;

        /// <summary>True when an obstacle blocks the line from the player's chest to this point's chest height.</summary>
        public bool IsHiddenFrom(Vector3 playerChest) =>
            Physics.Linecast(playerChest, transform.position + Vector3.up * ChestHeight, Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore);

        void OnDrawGizmos()
        {
            Gizmos.color = ReservedBy != null ? Color.cyan : new Color(0.2f, 0.8f, 0.2f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.1f, 0.3f);
        }
    }
}
