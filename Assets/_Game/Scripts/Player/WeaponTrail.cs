using UnityEngine;

namespace Razef.Player
{
    /// <summary>A light streak behind a melee weapon's tip while it swings (spec 2026-12-08 §3.2). It follows the
    /// attack animation, so it reads from any camera angle. Lives on a "TrailTip" child of the weapon model.</summary>
    [DisallowMultipleComponent]
    public class WeaponTrail : MonoBehaviour
    {
        /// <summary>Seconds a trail point lasts, and the trail's width at the tip (m).</summary>
        public const float Life = 0.2f, Width = 0.25f;
        /// <summary>The trail starts at this fraction of the windup (no streak while the arm draws back) and ends this
        /// many seconds after the impact.</summary>
        public const float StartFraction = 0.4f, FollowThrough = 0.08f;

        TrailRenderer trail;
        float elapsed = -1f;
        float windup;

        public TrailRenderer Trail => trail;

        /// <summary>The end of the longest axis of <paramref name="bounds"/> farther from <paramref name="grip"/> (both
        /// in the mesh's own space, where vendor weapons lie along an axis): the blade tip, spear point or hammer head.</summary>
        public static Vector3 TipPoint(Bounds bounds, Vector3 grip)
        {
            Vector3 e = bounds.extents;
            int axis = e.x >= e.y && e.x >= e.z ? 0 : e.y >= e.z ? 1 : 2;
            Vector3 hi = bounds.center, lo = bounds.center;
            hi[axis] += e[axis];
            lo[axis] -= e[axis];
            return (hi - grip).sqrMagnitude >= (lo - grip).sqrMagnitude ? hi : lo;
        }

        /// <summary><see cref="TipPoint(Bounds, Vector3)"/> with the grip at the origin.</summary>
        public static Vector3 TipPoint(Bounds bounds) => TipPoint(bounds, Vector3.zero);

        /// <summary>Whether the trail draws <paramref name="elapsed"/> seconds after the click of a swing whose impact
        /// lands at <paramref name="windup"/>.</summary>
        public static bool IsEmitting(float elapsed, float windup) =>
            elapsed >= windup * StartFraction && elapsed <= windup + FollowThrough;

        /// <summary>Adds a trail at the tip of <paramref name="visual"/>, held by <paramref name="mount"/>. Null when the
        /// model has no mesh.</summary>
        public static WeaponTrail Attach(GameObject visual, Transform mount, Material material)
        {
            if (visual == null || mount == null) return null;
            if (!MainMesh(visual, out var bounds, out var space)) return null;

            var go = new GameObject("TrailTip");
            go.transform.SetParent(visual.transform, false);
            // In the mesh's own space: the weapon is rotated in the hand, so a box in the hand's space would put the
            // tip beside the blade (review I2).
            go.transform.position = space.TransformPoint(TipPoint(bounds, space.InverseTransformPoint(mount.position)));

            var t = go.AddComponent<TrailRenderer>();
            t.time = Life;
            t.widthMultiplier = Width;
            t.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
            t.minVertexDistance = 0.02f;
            t.numCapVertices = 2;
            t.alignment = LineAlignment.View;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            t.receiveShadows = false;
            t.emitting = false;
            if (material != null) t.sharedMaterial = material;

            var trail = go.AddComponent<WeaponTrail>();
            trail.trail = t;
            return trail;
        }

        /// <summary>Starts a swing: the trail lights up between 40% of the windup and 0.08 s after the impact.</summary>
        public void Swing(float windupSeconds, Color color)
        {
            if (trail == null) trail = GetComponent<TrailRenderer>();
            if (trail == null) return;
            windup = Mathf.Max(0f, windupSeconds);
            elapsed = 0f;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(color, 0f), new GradientColorKey(color, 1f) },
                             new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            trail.colorGradient = gradient;
            trail.Clear();
            trail.emitting = IsEmitting(0f, windup);
        }

        /// <summary>The attack was dropped (dodge or death): stop drawing; what's drawn fades out.</summary>
        public void Stop()
        {
            elapsed = -1f;
            if (trail != null) trail.emitting = false;
        }

        void Update()
        {
            if (elapsed < 0f || trail == null) return;
            elapsed += Time.deltaTime;
            trail.emitting = IsEmitting(elapsed, windup);
            if (elapsed > windup + FollowThrough) elapsed = -1f;
        }

        /// <summary>The weapon's largest active mesh and the transform its bounds are in.</summary>
        static bool MainMesh(GameObject visual, out Bounds bounds, out Transform space)
        {
            bounds = default;
            space = null;
            float best = -1f;
            foreach (var mf in visual.GetComponentsInChildren<MeshFilter>())
            {
                if (mf.sharedMesh == null) continue;
                float size = Vector3.Scale(mf.sharedMesh.bounds.size, mf.transform.lossyScale).sqrMagnitude;
                if (size > best) { best = size; bounds = mf.sharedMesh.bounds; space = mf.transform; }
            }
            foreach (var smr in visual.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var t = smr.rootBone != null ? smr.rootBone : smr.transform; // localBounds are in the root bone's space
                float size = Vector3.Scale(smr.localBounds.size, t.lossyScale).sqrMagnitude;
                if (size > best) { best = size; bounds = smr.localBounds; space = t; }
            }
            return space != null;
        }
    }
}
