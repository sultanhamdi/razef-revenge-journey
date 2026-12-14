using System.Collections.Generic;
using Razef.Combat;
using Razef.Player;
using Unity.AI.Navigation;
using UnityEngine;

namespace Razef.PCG
{
    /// <summary>One continuous hazard, even where two sides meet. All distances are local to the altar.</summary>
    public sealed class BossLava : MonoBehaviour
    {
        public const float Damage = 3f;
        public const float TickSeconds = 1f;
        const float StepHeight = 0.2f;
        readonly List<Bounds> channels = new List<Bounds>();
        readonly List<Bounds> crossings = new List<Bounds>();
        Mesh surface;
        float nextTick;

        public void Build(DungeonRoom room, float tile, DungeonTheme theme, List<Bounds> floorReservations)
        {
            var body = gameObject.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var gate = room.doorways.Find(d => d.isEntrance);
            var offset = gate.cell - room.Center;
            float outer = room.width * tile * 0.5f - 3.4f;
            float inner = outer - 2.6f;
            var banks = new List<(Vector3 start, Vector3 end, Vector3 outward)>();
            foreach (var normal in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
            {
                bool alongX = normal.y != 0;
                float length = alongX ? outer : inner; // Only north/south own the corners.
                float gateCenter = (alongX ? offset.x : offset.y) * tile;
                bool entrance = normal == gate.outwardDirection;
                Vector3 across = alongX ? Vector3.right : Vector3.forward;
                Vector3 mid = new Vector3(normal.x, 0f, normal.y) * ((outer + inner) * 0.5f);

                void Channel(float start, float end)
                {
                    var center = mid + across * ((start + end) * 0.5f);
                    var size = alongX ? new Vector3(end - start, 0.6f, outer - inner)
                                      : new Vector3(outer - inner, 0.6f, end - start);
                    channels.Add(new Bounds(center, size));
                    floorReservations.Add(new Bounds(transform.position + center, size));
                    var trigger = gameObject.AddComponent<BoxCollider>();
                    trigger.isTrigger = true;
                    trigger.center = center;
                    trigger.size = size;

                    // Run the rim around the two contours, leaving the lava connected at corners.
                    var outwards = new Vector3(normal.x, 0, normal.y);
                    void Bank(float radius, Vector3 facing)
                    {
                        float a = start == -length ? -radius : start;
                        float b = end == length ? radius : end;
                        banks.Add((outwards * radius + across * a, outwards * radius + across * b, facing));
                    }
                    Bank(outer, outwards);
                    Bank(inner, -outwards);
                }

                if (entrance)
                {
                    Channel(-length, gateCenter - tile * 0.6f);
                    Channel(gateCenter + tile * 0.6f, length);
                }
                else Channel(-length, length);

                for (int i = -2; i <= 2; i += 2)
                {
                    float along = i * tile;
                    if (entrance && Mathf.Abs(along - gateCenter) < tile) continue;
                    AddStone(theme, mid + across * along, alongX, i == 0);
                }
            }
            BuildSurface(theme, banks);
        }

        void AddStone(DungeonTheme theme, Vector3 center, bool alongX, bool reverse)
        {
            // An even tread below the player's step offset, with rough edges overhanging it.
            var stone = new GameObject("BasaltCrossing");
            stone.transform.SetParent(transform.parent, false);
            stone.transform.position = transform.position + center;
            var size = alongX ? new Vector3(2.3f, StepHeight, 3f) : new Vector3(3f, StepHeight, 2.3f);
            var box = stone.AddComponent<BoxCollider>();
            box.size = size;
            box.center = Vector3.up * (StepHeight * 0.5f);
            crossings.Add(new Bounds(center, size));

            var rock = new GameObject("Stone_003");
            rock.transform.SetParent(stone.transform, false);
            rock.transform.localRotation = Quaternion.Euler(0f, (alongX ? 0 : 90) + (reverse ? 180 : 0), 0f);
            var mesh = theme.steppingStoneMesh;
            rock.AddComponent<MeshFilter>().sharedMesh = mesh;
            rock.AddComponent<MeshRenderer>().sharedMaterial = theme.steppingStoneMaterial;
            var b = mesh.bounds;
            var scale = new Vector3(2.9f / b.size.x, StepHeight / b.size.y, 3.65f / b.size.z);
            rock.transform.localScale = scale;
            rock.transform.localPosition = -(rock.transform.localRotation *
                Vector3.Scale(new Vector3(b.center.x, b.min.y, b.center.z), scale));
        }

        void BuildSurface(DungeonTheme theme, List<(Vector3 start, Vector3 end, Vector3 outward)> banks)
        {
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            var uv = new List<Vector2>();
            foreach (var b in channels)
            {
                int n = vertices.Count;
                void Corner(float x, float z)
                {
                    vertices.Add(new Vector3(x, 0.025f, z));
                    uv.Add(new Vector2(x, z) * 0.25f);
                }
                Corner(b.min.x, b.min.z);
                Corner(b.min.x, b.max.z);
                Corner(b.max.x, b.max.z);
                Corner(b.max.x, b.min.z);
                triangles.AddRange(new[] { n, n + 1, n + 2, n, n + 2, n + 3 });
            }
            // A low, bevelled basalt lip gives the channel depth without adding a collision edge.
            var rim = new List<int>();
            foreach (var (start, end, outward) in banks)
            {
                int n = vertices.Count;
                bool flip = Vector3.Cross(outward, end - start).y < 0f;
                void Row(Vector3 point, float u)
                {
                    // Mitre the corners so adjacent strips meet along the same diagonal.
                    var edge = Mathf.Approximately(Mathf.Abs(point.x), Mathf.Abs(point.z))
                        ? point / Vector3.Dot(outward, point) : outward;
                    vertices.Add(point + Vector3.up * 0.02f);
                    vertices.Add(point + Vector3.up * 0.095f + edge * 0.045f);
                    vertices.Add(point + edge * 0.22f);
                    uv.Add(new Vector2(u, 0f));
                    uv.Add(new Vector2(u, 0.25f));
                    uv.Add(new Vector2(u, 1f));
                }
                Row(flip ? end : start, 0f);
                Row(flip ? start : end, 1f);
                for (int i = n; i < n + 2; i++)
                    rim.AddRange(new[] { i, i + 1, i + 4, i, i + 4, i + 3 });
            }
            surface = new Mesh { name = "Inferno moat", subMeshCount = 2 };
            surface.SetVertices(vertices);
            surface.SetUVs(0, uv);
            surface.SetTriangles(triangles, 0);
            surface.SetTriangles(rim, 1);
            surface.RecalculateNormals();
            surface.RecalculateTangents();
            gameObject.AddComponent<MeshFilter>().sharedMesh = surface;
            var renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = new[] { theme.lavaMaterial, theme.steppingStoneMaterial };
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        public bool IsHot(Vector3 feet)
        {
            var local = transform.InverseTransformPoint(feet);
            if (local.y > 0.14f) return false;
            local.y = 0f;
            foreach (var stone in crossings)
                if (stone.Contains(local)) return false;
            foreach (var channel in channels)
                if (channel.Contains(local)) return true;
            return false;
        }

        void OnTriggerStay(Collider other)
        {
            if (Time.time < nextTick || !other.TryGetComponent<PlayerCombat>(out var player)
                || player.Health == null || player.Health.IsDead || !IsHot(player.transform.position)
                || !player.GetComponent<PlayerController>().IsGrounded) return;
            nextTick = Time.time + TickSeconds;
            player.Health.ApplyDamage(new DamageInfo
            {
                Amount = Damage, Instigator = gameObject, SourcePosition = player.transform.position,
                FromArea = true
            });
        }

        void OnDestroy()
        {
            if (surface == null) return;
            if (Application.isPlaying) Destroy(surface);
            else DestroyImmediate(surface);
        }
    }
}
