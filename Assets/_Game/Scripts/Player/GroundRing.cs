using UnityEngine;

namespace Razef.Player
{
    /// <summary>A thin ring on the floor marking the hammer's area of effect for a moment (spec 2026-12-08 §3.4).
    /// Fades on scaled time, so it holds while the game is paused.</summary>
    public class GroundRing : MonoBehaviour
    {
        public const float Life = 0.3f, LineWidth = 0.06f;
        const int Segments = 48;

        LineRenderer line;
        Color color;
        float age;

        public float Radius { get; private set; }

        /// <summary><paramref name="segments"/> points on a flat circle of <paramref name="radius"/> around the origin.</summary>
        public static Vector3[] Points(float radius, int segments)
        {
            var points = new Vector3[segments];
            for (int i = 0; i < segments; i++)
            {
                float a = Mathf.PI * 2f * i / segments;
                points[i] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
            }
            return points;
        }

        public static GroundRing Show(Vector3 center, float radius, Color color, Material material)
        {
            var go = new GameObject("GroundRing");
            // TransformZ alignment with Z pointing up lays the line flat on the floor.
            go.transform.SetPositionAndRotation(center, Quaternion.LookRotation(Vector3.up, Vector3.forward));
            var ring = go.AddComponent<GroundRing>();
            ring.Radius = radius;
            ring.color = color;

            var l = go.AddComponent<LineRenderer>();
            l.useWorldSpace = true;
            l.loop = true;
            l.alignment = LineAlignment.TransformZ;
            l.widthMultiplier = LineWidth;
            l.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            l.receiveShadows = false;
            if (material != null) l.sharedMaterial = material;
            var points = Points(radius, Segments);
            for (int i = 0; i < points.Length; i++) points[i] += center;
            l.positionCount = points.Length;
            l.SetPositions(points);
            ring.line = l;
            ring.Apply(1f);
            return ring;
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Life) { Destroy(gameObject); return; }
            Apply(1f - age / Life);
        }

        void Apply(float alpha)
        {
            var c = new Color(color.r, color.g, color.b, color.a * alpha);
            line.startColor = c;
            line.endColor = c;
        }
    }
}
