using UnityEngine;

namespace Razef.AI
{
    /// <summary>Outlines a boss strike on the floor during its windup (a cone, or a circle for 360°), so the player can
    /// read it and dodge. A LineRenderer, so it also shows in builds. Sits on the enemy root next to EnemyAttack; the
    /// line is a child (named explicitly, because the F1 debug lines are LineRenderers too).</summary>
    public class AreaTelegraph : MonoBehaviour
    {
        const int Segments = 40;
        const float Height = 0.06f;

        public LineRenderer line;

        void Awake()
        {
            if (line == null) return;
            line.useWorldSpace = true;
            line.loop = true;
            line.enabled = false;
        }

        public void Show(Vector3 origin, Vector3 forward, float range, float angle)
        {
            if (line == null) return;
            line.useWorldSpace = true;
            line.loop = true;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
            forward.Normalize();
            origin.y += Height;

            bool circle = angle >= 360f;
            int arc = circle ? Segments : Mathf.Max(4, Mathf.CeilToInt(Segments * angle / 360f));
            int count = circle ? arc : arc + 2;
            line.positionCount = count;
            float half = circle ? 180f : angle * 0.5f;
            int i = 0;
            if (!circle) line.SetPosition(i++, origin);
            for (int k = 0; k <= (circle ? arc - 1 : arc); k++)
            {
                float a = -half + (circle ? 360f : angle) * k / arc;
                line.SetPosition(i++, origin + Quaternion.Euler(0f, a, 0f) * forward * range);
            }
            line.enabled = true;
        }

        public void Hide()
        {
            if (line != null) line.enabled = false;
        }
    }
}
