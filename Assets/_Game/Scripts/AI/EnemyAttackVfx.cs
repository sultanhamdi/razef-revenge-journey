using System.Collections.Generic;
using Razef.Core;
using UnityEngine;

namespace Razef.AI
{
    public enum EnemyTelegraphKind
    {
        None,
        Melee,
        MeleeEnhanced,
        Feint,
        Shot,
        ShotSuppress,
        BossClaw,
        BossBreath,
        BossGust,
    }

    /// <summary>Archetype-specific attack telegraphs, weapon/fist trails, muzzle bursts and impact VFX for enemies.
    /// Replaces the old blank-white body glow during attack windups while keeping EnemyAttack's 0.1 s hit flash intact.</summary>
    public class EnemyAttackVfx : MonoBehaviour
    {
        const float TrailStartFraction = 0.4f;
        const float TrailFollowThrough = 0.12f;
        const float TrailLifetime = 0.2f;

        [Header("Profile")]
        public EnemyArchetype archetype;
        public bool isElite;
        public Color primaryColor = new Color(1f, 0.6f, 0.24f);
        public Color enhancedColor = new Color(1f, 0.16f, 0.1f);
        public float chargeRadius = 0.28f;
        public float trailWidth = 0.22f;

        [Header("Bone Sockets (wired by PrefabBuilder)")]
        public Transform[] chargeSockets = new Transform[0];
        public Transform muzzleSocket;
        public Transform[] secondarySockets = new Transform[0];
        public Transform[] trailSockets = new Transform[0];

        [Header("URP Materials (wired by PrefabBuilder)")]
        public Material glowMaterial;
        public Material glintMaterial;
        public Material trailMaterial;

        [Header("Impact / Strike VFX Prefabs")]
        public GameObject meleeImpactVfx;
        public GameObject enhancedImpactVfx;
        public GameObject roarVfx;

        readonly List<GameObject> activeCharges = new List<GameObject>();
        readonly List<TrailRenderer> trails = new List<TrailRenderer>();
        float trailElapsed = -1f;
        float trailWindup;

        public bool IsTelegraphing => activeCharges.Count > 0;

        void Awake()
        {
            InitTrails();
        }

        void OnDestroy()
        {
            CancelAll();
        }

        void Update()
        {
            if (trailElapsed < 0f || trails.Count == 0) return;
            trailElapsed += Time.deltaTime;
            bool emit = trailElapsed >= trailWindup * TrailStartFraction && trailElapsed <= trailWindup + TrailFollowThrough;
            SetTrailsEmitting(emit);
            if (trailElapsed > trailWindup + TrailFollowThrough)
            {
                trailElapsed = -1f;
                SetTrailsEmitting(false);
            }
        }

        void InitTrails()
        {
            trails.Clear();
            if (trailSockets == null || trailSockets.Length == 0) return;
            Material mat = trailMaterial != null ? trailMaterial : glowMaterial;
            foreach (var socket in trailSockets)
            {
                if (socket == null) continue;
                var tr = socket.GetComponent<TrailRenderer>();
                if (tr == null) tr = socket.gameObject.AddComponent<TrailRenderer>();
                tr.time = TrailLifetime;
                tr.widthMultiplier = trailWidth;
                tr.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0f);
                tr.minVertexDistance = 0.03f;
                tr.numCapVertices = 2;
                tr.alignment = LineAlignment.View;
                tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                tr.receiveShadows = false;
                tr.emitting = false;
                if (mat != null) tr.sharedMaterial = mat;
                trails.Add(tr);
            }
        }

        /// <summary>Starts the archetype-specific windup telegraph (glowing staff tip, glowing fists, blade glint,
        /// dragon mouth/claws/wings) and arms swing trails for melee strikes.</summary>
        public void BeginTelegraph(EnemyTelegraphKind kind, float windupDuration)
        {
            EndTelegraph();
            if (kind == EnemyTelegraphKind.None) return;

            Transform[] sockets = SocketsFor(kind);
            Color color = ColorFor(kind);
            bool addGlint = kind == EnemyTelegraphKind.Feint || archetype == EnemyArchetype.Flanker || archetype == EnemyArchetype.Shooter;
            float radius = chargeRadius;
            if (kind == EnemyTelegraphKind.MeleeEnhanced || kind == EnemyTelegraphKind.ShotSuppress) radius *= 1.25f;
            if (kind == EnemyTelegraphKind.BossBreath) radius *= 1.6f;

            foreach (var socket in sockets)
            {
                if (socket == null) continue;
                activeCharges.Add(SpawnCharge(socket, color, radius, addGlint));
            }

            if (kind == EnemyTelegraphKind.Melee || kind == EnemyTelegraphKind.MeleeEnhanced || kind == EnemyTelegraphKind.BossClaw)
                StartTrails(windupDuration, color);
        }

        /// <summary>Stops active windup charge VFX (called when the strike fires or ends). Trails finish their follow-through.</summary>
        public void EndTelegraph()
        {
            for (int i = 0; i < activeCharges.Count; i++)
            {
                if (activeCharges[i] != null) SafeDestroy(activeCharges[i]);
            }
            activeCharges.Clear();
        }

        /// <summary>Immediately clears both charge VFX and swing trails (on stagger, cancel, or death).</summary>
        public void CancelAll()
        {
            EndTelegraph();
            trailElapsed = -1f;
            SetTrailsEmitting(false);
        }

        /// <summary>World position of the projectile muzzle (e.g. Lich StaffTip). Uses a chest-to-tip linecast against
        /// Obstacles so a long staff peeking past a pillar never spawns a bolt inside or behind a wall.</summary>
        public Vector3 GetMuzzlePosition(Vector3 chestFallback)
        {
            if (muzzleSocket == null) return chestFallback + transform.forward * 0.7f;
            Vector3 tip = muzzleSocket.position;
            Vector3 delta = tip - chestFallback;
            float dist = delta.magnitude;
            if (dist > 0.05f && Physics.Linecast(chestFallback, tip, out var hit, Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore))
                return hit.point - (delta / dist) * 0.25f;
            return tip;
        }

        /// <summary>Spawns a frost/arcane muzzle flash at the staff tip when the Shooter fires.</summary>
        public void TriggerShotRelease(Vector3 muzzlePos, Vector3 direction, bool suppress)
        {
            Color color = suppress ? enhancedColor : primaryColor;
            var root = new GameObject("EnemyShotMuzzle");
            root.transform.position = muzzlePos;
            root.transform.rotation = direction.sqrMagnitude > 1e-6f ? Quaternion.LookRotation(direction) : transform.rotation;

            var ps = NewStoppedParticleSystem(root);
            var ren = root.GetComponent<ParticleSystemRenderer>();
            if (glowMaterial != null) ren.sharedMaterial = glowMaterial;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var main = ps.main;
            main.duration = 0.25f;
            main.loop = false;
            main.startLifetime = 0.2f;
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.8f, 3.6f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.28f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;

            var em = ps.emission;
            em.rateOverTime = 0f;
            em.SetBursts(new[] { new ParticleSystem.Burst(0f, suppress ? (short)18 : (short)12) });

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = suppress ? 34f : 22f;
            shape.radius = 0.06f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(color, 0.35f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.8f, 0.4f), new GradientAlphaKey(0f, 1f) });
            col.color = grad;

            if (glintMaterial != null)
                AddStarGlint(root.transform, color, suppress ? 0.9f : 0.65f, 0.16f, loop: false);

            ps.Play(true);
            SafeDestroy(root, 0.6f);
        }

        /// <summary>Spawns the melee strike VFX (Vanguard ground slam, Elite fiery slam, Flanker slash/backstab).</summary>
        public void TriggerMeleeImpact(bool enhanced, Vector3 origin, Vector3 forward, float range)
        {
            GameObject prefab = (enhanced && enhancedImpactVfx != null) ? enhancedImpactVfx : meleeImpactVfx;
            if (prefab == null) return;

            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) forward = transform.forward;
            else forward.Normalize();

            Vector3 pos;
            Quaternion rot;
            if (archetype == EnemyArchetype.Flanker)
            {
                pos = origin + forward * 0.8f + Vector3.up * 0.95f;
                rot = Quaternion.LookRotation(forward) * prefab.transform.rotation;
            }
            else
            {
                float reach = Mathf.Clamp(range * 0.55f, 0.7f, 1.35f);
                pos = origin + forward * reach + Vector3.up * 0.08f;
                rot = Quaternion.LookRotation(forward);
            }

            var vfx = Instantiate(prefab, pos, rot);
            foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>(true))
                if (!ps.isPlaying) ps.Play(true);
            SafeDestroy(vfx, 2.5f);
        }

        /// <summary>Spawns the Dragon's Phase-2 Enraged roar burst.</summary>
        public void TriggerRoar()
        {
            Vector3 pos = muzzleSocket != null ? muzzleSocket.position : transform.position + Vector3.up * 3.2f;
            if (roarVfx != null)
            {
                var vfx = Instantiate(roarVfx, new Vector3(transform.position.x, transform.position.y + 0.15f, transform.position.z), transform.rotation);
                foreach (var ps in vfx.GetComponentsInChildren<ParticleSystem>(true))
                    if (!ps.isPlaying) ps.Play(true);
                SafeDestroy(vfx, 3f);
            }

            var burst = SpawnCharge(muzzleSocket != null ? muzzleSocket : transform, enhancedColor, chargeRadius * 2.2f, true);
            SafeDestroy(burst, 1.2f);
        }

        Transform[] SocketsFor(EnemyTelegraphKind kind)
        {
            if (kind == EnemyTelegraphKind.BossBreath && muzzleSocket != null)
                return new[] { muzzleSocket };
            if (kind == EnemyTelegraphKind.BossGust && secondarySockets != null && secondarySockets.Length > 0)
                return secondarySockets;
            if (chargeSockets != null && chargeSockets.Length > 0)
                return chargeSockets;
            return muzzleSocket != null ? new[] { muzzleSocket } : new[] { transform };
        }

        Color ColorFor(EnemyTelegraphKind kind) => kind switch
        {
            EnemyTelegraphKind.MeleeEnhanced => enhancedColor,
            EnemyTelegraphKind.ShotSuppress => enhancedColor,
            EnemyTelegraphKind.BossBreath => enhancedColor,
            EnemyTelegraphKind.BossClaw => enhancedColor,
            _ => isElite ? enhancedColor : primaryColor,
        };

        GameObject SpawnCharge(Transform socket, Color color, float radius, bool addGlint)
        {
            var go = new GameObject("AttackTelegraphVfx");
            go.transform.SetParent(socket, false);
            go.transform.localPosition = Vector3.zero;
            go.transform.localRotation = Quaternion.identity;

            // Core pulsing glow + inward-pulling energy motes
            var ps = NewStoppedParticleSystem(go);
            var ren = go.GetComponent<ParticleSystemRenderer>();
            if (glowMaterial != null) ren.sharedMaterial = glowMaterial;
            ren.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ren.receiveShadows = false;

            var main = ps.main;
            main.loop = true;
            main.duration = 0.5f;
            main.startLifetime = 0.22f;
            main.startSpeed = -radius * 2.2f;
            main.startSize = new ParticleSystem.MinMaxCurve(radius * 0.55f, radius * 1.15f);
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 32;

            var em = ps.emission;
            em.rateOverTime = 55f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius * 0.7f;

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(color, 0f), new GradientColorKey(Color.white, 0.75f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.2f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
            col.color = g;

            // Bright stationary core
            var coreGo = new GameObject("Core");
            coreGo.transform.SetParent(go.transform, false);
            var corePs = NewStoppedParticleSystem(coreGo);
            var coreRen = coreGo.GetComponent<ParticleSystemRenderer>();
            if (glowMaterial != null) coreRen.sharedMaterial = glowMaterial;
            coreRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var cMain = corePs.main;
            cMain.loop = true;
            cMain.duration = 0.4f;
            cMain.startLifetime = 0.16f;
            cMain.startSpeed = 0f;
            cMain.startSize = new ParticleSystem.MinMaxCurve(radius * 1.1f, radius * 1.5f);
            cMain.startColor = Color.Lerp(color, Color.white, 0.35f);
            cMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            cMain.maxParticles = 12;
            var cEm = corePs.emission;
            cEm.rateOverTime = 35f;
            var cShape = corePs.shape;
            cShape.enabled = false;

            if (addGlint && glintMaterial != null)
                AddStarGlint(go.transform, color, radius * 2.6f, 0.25f, loop: true);

            // Local Point Light so the glowing weapon/staff/mouth illuminates the enemy
            var lightGo = new GameObject("TelegraphLight");
            lightGo.transform.SetParent(go.transform, false);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.range = Mathf.Clamp(radius * 12f, 2.5f, 8f);
            light.intensity = 2.4f;
            light.shadows = LightShadows.None;

            ps.Play(true);
            corePs.Play(true);
            return go;
        }

        void AddStarGlint(Transform parent, Color color, float size, float lifetime, bool loop)
        {
            var glintGo = new GameObject("Glint");
            glintGo.transform.SetParent(parent, false);
            var gPs = NewStoppedParticleSystem(glintGo);
            var gRen = glintGo.GetComponent<ParticleSystemRenderer>();
            gRen.sharedMaterial = glintMaterial;
            gRen.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            var gMain = gPs.main;
            gMain.loop = loop;
            gMain.duration = lifetime;
            gMain.startLifetime = lifetime;
            gMain.startSpeed = 0f;
            gMain.startSize = size;
            gMain.startColor = Color.Lerp(color, Color.white, 0.5f);
            gMain.simulationSpace = ParticleSystemSimulationSpace.Local;
            gMain.maxParticles = 6;

            var gEm = gPs.emission;
            if (loop) gEm.rateOverTime = 6f;
            else
            {
                gEm.rateOverTime = 0f;
                gEm.SetBursts(new[] { new ParticleSystem.Burst(0f, 1) });
            }

            var gShape = gPs.shape;
            gShape.enabled = false;

            var gSize = gPs.sizeOverLifetime;
            gSize.enabled = true;
            gSize.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(
                new Keyframe(0f, 0.3f), new Keyframe(0.35f, 1f), new Keyframe(1f, 0f)));

            gPs.Play(true);
        }

        void StartTrails(float windupDuration, Color color)
        {
            if (trails.Count == 0) InitTrails();
            if (trails.Count == 0) return;
            trailWindup = Mathf.Max(0f, windupDuration);
            trailElapsed = 0f;

            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.Lerp(color, Color.white, 0.3f), 0f), new GradientColorKey(color, 1f) },
                new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
            for (int i = 0; i < trails.Count; i++)
            {
                if (trails[i] == null) continue;
                trails[i].colorGradient = grad;
                trails[i].Clear();
                trails[i].emitting = trailWindup <= 0f;
            }
        }

        void SetTrailsEmitting(bool on)
        {
            for (int i = 0; i < trails.Count; i++)
                if (trails[i] != null) trails[i].emitting = on;
        }

        static ParticleSystem NewStoppedParticleSystem(GameObject go)
        {
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            return ps;
        }

        static void SafeDestroy(GameObject go, float delay = 0f)
        {
            if (go == null) return;
            if (Application.isPlaying) Destroy(go, delay);
            else DestroyImmediate(go);
        }
    }
}
