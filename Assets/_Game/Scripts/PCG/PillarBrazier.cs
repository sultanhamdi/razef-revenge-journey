using UnityEngine;

namespace Razef.PCG
{
    /// <summary>Animates the crystal and its glow independently of the stone bowl.</summary>
    public sealed class PillarBrazier : MonoBehaviour
    {
        [SerializeField] MeshRenderer gem;
        [SerializeField] Light glow;

        Vector3 rest;
        Quaternion orientation;
        float motionTime;
        bool initialized;

        public void Configure(int pillarIndex)
        {
            rest = transform.InverseTransformPoint(gem.transform.position);
            orientation = Quaternion.Inverse(transform.rotation) * gem.transform.rotation;
            motionTime = pillarIndex * 0.73f;
            initialized = true;
            MoveGem();
        }

        void Update()
        {
            if (!initialized) return;
            motionTime += Time.deltaTime;
            MoveGem();
        }

        void MoveGem()
        {
            float lift = 0.14f + 0.065f * Mathf.Sin(motionTime * 2f);
            var center = transform.TransformPoint(rest + Vector3.up * lift);
            var spin = Quaternion.AngleAxis(motionTime * 48f, Vector3.up);
            gem.transform.SetPositionAndRotation(center, transform.rotation * spin * orientation);
            glow.transform.position = center;
        }
    }
}
