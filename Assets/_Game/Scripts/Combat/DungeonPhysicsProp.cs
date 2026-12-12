using System.Collections.Generic;
using Razef.Core;
using UnityEngine;

namespace Razef.Combat
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class DungeonPhysicsProp : MonoBehaviour
    {
        Rigidbody body;

        void Awake() => body = GetComponent<Rigidbody>();

        public void ApplyImpact(Vector3 point, Vector3 impulse)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (body == null || body.isKinematic || impulse.sqrMagnitude < 1e-6f) return;
            body.AddForceAtPosition(impulse, point, ForceMode.Impulse);
        }

        public void Push(Vector3 direction, float force)
        {
            if (body == null) body = GetComponent<Rigidbody>();
            if (body == null || body.isKinematic || force <= 0f) return;
            direction.y = Mathf.Max(direction.y, 0.12f);
            ApplyImpact(body.worldCenterOfMass + Vector3.up * 0.3f, direction.normalized * force);
        }

        public static void ApplyRadialImpulse(Vector3 center, float radius, float force)
        {
            if (radius <= 0f || force <= 0f) return;
            var affected = new HashSet<DungeonPhysicsProp>();
            foreach (var collider in Physics.OverlapSphere(center, radius,
                         Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore))
            {
                var prop = collider.GetComponentInParent<DungeonPhysicsProp>();
                if (prop == null || !affected.Add(prop)) continue;
                var body = prop.GetComponent<Rigidbody>();
                Vector3 point = collider.ClosestPoint(center);
                Vector3 offset = point - center;
                float distance = offset.magnitude;
                float strength = force * (1f - Mathf.Clamp01(distance / radius));
                if (strength > 0f)
                    prop.ApplyImpact(point, (offset.normalized + Vector3.up * 0.25f).normalized * strength);
            }
        }
    }
}
