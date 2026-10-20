using UnityEngine;

namespace Razef.Core
{
    /// <summary>Tilted top-down follow camera (design doc §1).</summary>
    public class CameraFollow : MonoBehaviour
    {
        public Transform target;
        public float pitch = 55f;
        public float distance = 18f;
        [Tooltip("Multiplier on distance, set per level by GameManager (LevelRoot.cameraZoom).")]
        public float zoom = 1f;
        public float smoothTime = 0.15f;

        Vector3 velocity;

        Vector3 Desired => target.position - Quaternion.Euler(pitch, 0f, 0f) * Vector3.forward * (distance * zoom);

        public void SnapToTarget()
        {
            if (target == null) return;
            transform.SetPositionAndRotation(Desired, Quaternion.Euler(pitch, 0f, 0f));
            velocity = Vector3.zero;
        }

        void LateUpdate()
        {
            if (target == null) return;
            transform.position = Vector3.SmoothDamp(transform.position, Desired, ref velocity, smoothTime, Mathf.Infinity, Time.unscaledDeltaTime);
            transform.rotation = Quaternion.Euler(pitch, 0f, 0f);
        }
    }
}
