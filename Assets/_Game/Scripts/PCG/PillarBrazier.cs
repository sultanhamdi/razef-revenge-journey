using UnityEngine;

namespace Razef.PCG
{
    /// <summary>Animates the crystal and its glow independently of the stone bowl.</summary>
    public sealed class PillarBrazier : MonoBehaviour
    {
        [SerializeField] MeshRenderer gem;
        [SerializeField] Light glow;

        static readonly Color32[] Palette =
        {
            new Color32(255, 197,  30, 255), // Gold
            new Color32( 47, 238,  91, 255), // Alchemist green
            new Color32( 82, 205, 255, 255), // Ice blue
            new Color32(177,  70, 255, 255), // Arcane purple
            new Color32(222,  12,  32, 255), // Blood red
            new Color32(255,  86,  10, 255)  // Lava orange
        };
        public const float SecondsPerColor = 2.5f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        MaterialPropertyBlock tint;
        Vector3 rest;
        Quaternion orientation;
        float motionTime, cycleTime;
        int level;
        bool cleared;

        public void Configure(int levelIndex, int pillarIndex)
        {
            level = levelIndex;
            rest = transform.InverseTransformPoint(gem.transform.position);
            orientation = Quaternion.Inverse(transform.rotation) * gem.transform.rotation;
            motionTime = pillarIndex * 0.73f;
            tint = new MaterialPropertyBlock();
            ApplyTint(ColorAt(level, 0f));
            MoveGem();
        }

        public void Celebrate() => cleared = true;

        public static Color ColorAt(int levelIndex, float seconds)
        {
            float step = seconds / SecondsPerColor;
            int whole = Mathf.FloorToInt(step);
            int from = (levelIndex - 1 + whole) % Palette.Length;
            return Color.Lerp(Palette[from], Palette[(from + 1) % Palette.Length],
                Mathf.SmoothStep(0f, 1f, step - whole));
        }

        void Update()
        {
            if (tint == null) return;
            // Victory freezes gameplay immediately. Keep the cleared room's celebration visible.
            float dt = cleared ? Time.unscaledDeltaTime : Time.deltaTime;
            motionTime += dt;
            MoveGem();
            if (!cleared) return;
            cycleTime += dt;
            ApplyTint(ColorAt(level, cycleTime));
        }

        void MoveGem()
        {
            float lift = 0.14f + 0.065f * Mathf.Sin(motionTime * 2f);
            var center = transform.TransformPoint(rest + Vector3.up * lift);
            var spin = Quaternion.AngleAxis(motionTime * 48f, Vector3.up);
            gem.transform.SetPositionAndRotation(center, transform.rotation * spin * orientation);
            glow.transform.position = center;
        }

        void ApplyTint(Color color)
        {
            tint.SetColor(BaseColor, color);
            tint.SetColor(EmissionColor, color * 1.35f);
            gem.SetPropertyBlock(tint);
            glow.color = color;
        }
    }
}
