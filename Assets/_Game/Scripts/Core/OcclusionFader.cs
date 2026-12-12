using System.Collections.Generic;
using UnityEngine;

namespace Razef.Core
{
    /// <summary>Hides scenery standing between the camera and the player (the south wall, a pillar) so the player is
    /// never lost behind it: those renderers draw only their shadow until the view is clear again. An enemy is hidden
    /// only when it stands right at the lens (enemies don't push the camera). Added to the camera by GameManager.</summary>
    public class OcclusionFader : MonoBehaviour
    {
        const float Radius = 0.35f;
        const float ChestHeight = 1.2f;
        const float StopShort = 0.8f;
        const float EnemyRange = 1f;

        public Transform target;

        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode> hidden = new Dictionary<Renderer, UnityEngine.Rendering.ShadowCastingMode>();
        readonly HashSet<Renderer> blocking = new HashSet<Renderer>();
        readonly List<Renderer> restore = new List<Renderer>();
        readonly Collider[] near = new Collider[8];
        int mask;

        void Awake() => mask = ~Layers.Mask(Layers.Player, Layers.Enemy, Layers.Projectile);

        void LateUpdate()
        {
            blocking.Clear();
            if (target != null)
            {
                Vector3 from = transform.position;
                Vector3 to = target.position + Vector3.up * ChestHeight;
                Vector3 dir = to - from;
                float dist = dir.magnitude - StopShort;
                if (dist > 0f)
                {
                    int n = Physics.SphereCastNonAlloc(from, Radius, dir.normalized, hits, dist, mask, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) Block(hits[i].collider);
                    Vector3 ahead = from + dir.normalized * Mathf.Min(EnemyRange, dist);
                    n = Physics.OverlapCapsuleNonAlloc(from, ahead, Radius, near, Layers.Mask(Layers.Enemy), QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++) Block(near[i]);
                }
            }

            foreach (var r in blocking)
            {
                if (hidden.ContainsKey(r)) continue;
                hidden[r] = r.shadowCastingMode;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;
            }

            restore.Clear();
            foreach (var pair in hidden)
                if (pair.Key == null || !blocking.Contains(pair.Key)) restore.Add(pair.Key);
            foreach (var r in restore)
            {
                if (r != null) r.shadowCastingMode = hidden[r];
                hidden.Remove(r);
            }
        }

        void Block(Collider collider)
        {
            foreach (var r in collider.GetComponentsInChildren<Renderer>())
                if (r.enabled && !(r is ParticleSystemRenderer) && !(r is LineRenderer)) blocking.Add(r);
        }
    }
}
