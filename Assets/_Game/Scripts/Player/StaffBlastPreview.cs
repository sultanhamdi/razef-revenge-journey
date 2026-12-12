using Razef.Combat;
using Razef.Core;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>While the staff aims (right click), a ring on the floor shows where the fireball would burst and how wide
    /// (spec 2026-12-12 ciri khas §4): green, gold when an enemy stands inside. Added by <see cref="PlayerCombat"/>.</summary>
    public class StaffBlastPreview : MonoBehaviour
    {
        const int Segments = 48;
        const float LineWidth = 0.07f, FloorGap = 0.06f, WallGap = 0.2f;
        static readonly Color Empty = new Color(0.45f, 0.95f, 0.55f, 0.75f);
        static readonly Color Target = new Color(1f, 0.72f, 0.2f, 1f);

        PlayerCombat combat;
        PlayerWeaponVisual visual;
        LineRenderer ring;
        float shownRadius;
        Vector3[] circle;
        readonly Vector3[] points = new Vector3[Segments];
        readonly Collider[] inside = new Collider[16];

        public bool Visible => ring != null && ring.enabled;
        /// <summary>The ring's centre on the floor.</summary>
        public Vector3 Center { get; private set; }
        public bool HasTarget { get; private set; }

        void Awake()
        {
            combat = GetComponent<PlayerCombat>();
            visual = GetComponent<PlayerWeaponVisual>();
        }

        void OnDisable()
        {
            if (ring != null) ring.enabled = false;
        }

        void OnDestroy()
        {
            if (ring != null) Destroy(ring.gameObject);
        }

        void LateUpdate()
        {
            var stats = combat != null && combat.Build != null ? combat.Build.Stats : null;
            bool show = stats != null && stats.AttackType == AttackType.MagicProjectile && stats.AoERadius > 0f && combat.IsAiming
                && combat.Controller != null && TryFindBlast(transform.position, combat.Controller.AimPoint, stats.AoERadius, out var floor, out var burst)
                && Show(floor, burst, stats.AoERadius);
            if (!show && ring != null) ring.enabled = false;
        }

        /// <summary>Where a fireball from <paramref name="feet"/> toward <paramref name="aim"/> bursts, and the floor under
        /// it. False when it would fly off into the open or burst too high to reach the floor.</summary>
        public static bool TryFindBlast(Vector3 feet, Vector3 aim, float radius, out Vector3 floor, out Vector3 burst)
        {
            floor = burst = default;
            Vector3 from = feet + Vector3.up * WeaponAttackExecutor.ProjectileHeight;
            Vector3 to = aim - from;
            if (to.sqrMagnitude < 1e-4f) return false;
            Vector3 dir = to.normalized;
            int world = ~Layers.Mask(Layers.Player, Layers.Enemy, Layers.Projectile, 2);
            if (!Physics.Raycast(from, dir, out var hit, to.magnitude + 0.5f, world | Layers.Mask(Layers.Enemy), QueryTriggerInteraction.Ignore)) return false;
            burst = hit.point - dir * Mathf.Min(WallGap, hit.distance);
            if (!Physics.Raycast(burst + Vector3.up * 0.05f, Vector3.down, out var ground, radius, world, QueryTriggerInteraction.Ignore)) return false;
            floor = ground.point;
            return true;
        }

        bool Show(Vector3 floor, Vector3 burst, float radius)
        {
            if (ring == null) Build();
            if (circle == null || !Mathf.Approximately(shownRadius, radius))
            {
                circle = GroundRing.Points(radius, Segments);
                shownRadius = radius;
            }
            Center = floor + Vector3.up * FloorGap;
            for (int i = 0; i < Segments; i++) points[i] = circle[i] + Center;
            ring.SetPositions(points);

            HasTarget = false;
            int count = Physics.OverlapSphereNonAlloc(burst, radius, inside, Layers.Mask(Layers.Enemy), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count && !HasTarget; i++)
            {
                var h = inside[i].GetComponentInParent<Health>();
                HasTarget = h != null && !h.IsDead;
            }
            ring.startColor = ring.endColor = HasTarget ? Target : Empty;
            ring.enabled = true;
            return true;
        }

        void Build()
        {
            var go = new GameObject("StaffBlastPreview");
            // TransformZ alignment with Z pointing up lays the line flat on the floor (like GroundRing).
            go.transform.rotation = Quaternion.LookRotation(Vector3.up, Vector3.forward);
            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = true;
            ring.loop = true;
            ring.alignment = LineAlignment.TransformZ;
            ring.widthMultiplier = LineWidth;
            ring.positionCount = Segments;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            if (visual != null && visual.TrailMaterial != null) ring.sharedMaterial = visual.TrailMaterial;
        }
    }
}
