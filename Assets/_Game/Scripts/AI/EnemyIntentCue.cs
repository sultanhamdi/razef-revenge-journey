using Razef.DebugTools;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Debug-only (F1) visualisation of the squad's plan: a thin ring under each enemy, coloured by
    /// its role (Anchor red, Pincer violet, Support amber, Reserve grey, Regroup blue). The ring pulses wide when the
    /// role changes and when the enemy first joins the fight, so the squad reorganisation is visible in debug mode.</summary>
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyIntentCue : MonoBehaviour
    {
        const int Segments = 28;
        const float Radius = 0.75f;
        const float PulseSeconds = 0.6f;
        const float PulseScale = 1.9f;
        const float Width = 0.06f;
        const float Height = 0.06f;

        EnemyBrain brain;
        LineRenderer ring;
        SquadRole shownRole = SquadRole.None;
        bool wasAware;
        float pulseLeft;

        public static Color ColorOf(SquadRole role) => role switch
        {
            SquadRole.Anchor => new Color(0.95f, 0.3f, 0.2f),
            SquadRole.Pincer => new Color(0.7f, 0.35f, 1f),
            SquadRole.Support => new Color(1f, 0.75f, 0.2f),
            SquadRole.Reserve => new Color(0.6f, 0.6f, 0.6f),
            SquadRole.Regroup => new Color(0.3f, 0.6f, 1f),
            _ => Color.clear,
        };

        void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            var go = new GameObject("IntentCue");
            go.transform.SetParent(transform, false);
            ring = go.AddComponent<LineRenderer>();
            ring.useWorldSpace = false;
            ring.loop = true;
            ring.positionCount = Segments;
            ring.widthMultiplier = Width;
            ring.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            ring.receiveShadows = false;
            ring.sharedMaterial = SharedMaterial();
            SetRadius(Radius);
            ring.enabled = false;
        }

        void LateUpdate()
        {
            if (brain.Definition == null || brain.Health.IsDead)
            {
                ring.enabled = false;
                return;
            }
            var c = brain.LastContext;
            bool aware = c.IsAware;
            var role = aware ? c.Role : SquadRole.None;
            if (role != shownRole || (aware && !wasAware)) pulseLeft = PulseSeconds;
            shownRole = role;
            wasAware = aware;

            ring.enabled = AIDebugMode.Enabled && role != SquadRole.None;
            if (!ring.enabled) return;
            Color color = ColorOf(role);
            float pulse = Mathf.Clamp01(pulseLeft / PulseSeconds);
            pulseLeft -= Time.deltaTime;
            SetRadius(Radius * Mathf.Lerp(1f, PulseScale, pulse));
            ring.widthMultiplier = Width * (1f + 1.5f * pulse);
            ring.startColor = ring.endColor = color;
        }

        static Material material;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => material = null;

        /// <summary>Unlit and vertex-coloured (Sprites/Default is always included in builds), so each ring takes its
        /// role colour from the LineRenderer.</summary>
        static Material SharedMaterial()
        {
            if (material != null) return material;
            var shader = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Particles/Unlit");
            material = new Material(shader) { name = "IntentCue (runtime)" };
            return material;
        }

        void SetRadius(float r)
        {
            for (int i = 0; i < Segments; i++)
            {
                float a = i * Mathf.PI * 2f / Segments;
                ring.SetPosition(i, new Vector3(Mathf.Cos(a) * r, Height, Mathf.Sin(a) * r));
            }
        }
    }
}
