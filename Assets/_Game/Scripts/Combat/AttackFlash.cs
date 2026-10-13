using Razef.Stats;
using UnityEngine;

namespace Razef.Combat
{
    /// <summary>A 0.1 s translucent shape on the floor showing what an attack covered (greybox feedback).</summary>
    public class AttackFlash : MonoBehaviour
    {
        const float Lifetime = 0.1f;
        const int ArcSegments = 16;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        float age;
        Mesh mesh;

        public static void Show(Material material, Vector3 origin, Vector3 direction, ComputedStats stats, Color color)
        {
            if (material == null || stats.AttackType == AttackType.Projectile || stats.AttackType == AttackType.MagicProjectile) return;

            var go = new GameObject("AttackFlash");
            go.transform.SetPositionAndRotation(new Vector3(origin.x, origin.y + 0.05f, origin.z),
                Quaternion.LookRotation(direction.sqrMagnitude > 1e-6f ? direction : Vector3.forward));
            var flash = go.AddComponent<AttackFlash>();
            flash.mesh = stats.AttackType switch
            {
                AttackType.Pierce => Box(stats.Range, stats.PierceWidth),
                AttackType.Radial => Sector(stats.AoERadius, 360f),
                _ => Sector(stats.Range, stats.ArcAngle),
            };
            go.AddComponent<MeshFilter>().sharedMesh = flash.mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColor, new Color(color.r, color.g, color.b, 0.45f));
            renderer.SetPropertyBlock(block);
        }

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Lifetime) Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);
        }

        static Mesh Sector(float radius, float arcDeg)
        {
            var vertices = new Vector3[ArcSegments + 2];
            var triangles = new int[ArcSegments * 3];
            vertices[0] = Vector3.zero;
            for (int i = 0; i <= ArcSegments; i++)
            {
                float a = Mathf.Deg2Rad * (-arcDeg * 0.5f + arcDeg * i / ArcSegments);
                vertices[i + 1] = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a)) * radius;
            }
            for (int i = 0; i < ArcSegments; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = i + 2;
            }
            return Build(vertices, triangles);
        }

        static Mesh Box(float length, float width)
        {
            float w = width * 0.5f;
            var vertices = new[] { new Vector3(-w, 0, 0), new Vector3(-w, 0, length), new Vector3(w, 0, length), new Vector3(w, 0, 0) };
            return Build(vertices, new[] { 0, 1, 2, 0, 2, 3 });
        }

        static Mesh Build(Vector3[] vertices, int[] triangles)
        {
            var m = new Mesh { vertices = vertices, triangles = triangles };
            m.RecalculateNormals();
            return m;
        }
    }
}
