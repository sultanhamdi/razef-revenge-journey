using Razef.AI;
using TMPro;
using UnityEngine;

namespace Razef.DebugTools
{
    /// <summary>F1 visualisation of one enemy's "mind" (design doc §9): FOV cone outline (yellow), line of sight to the
    /// player (red, only while seeing), NavMesh path (cyan) and a billboard with State / Target / top utility scores.
    /// Drawn with LineRenderers so it also works in builds, not just Scene-view gizmos.</summary>
    [RequireComponent(typeof(EnemyBrain))]
    public class EnemyDebugView : MonoBehaviour
    {
        const int ArcSegments = 16;
        const float LineHeight = 0.1f;

        public LineRenderer fovLine;
        public LineRenderer losLine;
        public LineRenderer pathLine;
        public TMP_Text label;

        EnemyBrain brain;
        readonly Vector3[] fovPoints = new Vector3[ArcSegments + 3];

        void Awake()
        {
            brain = GetComponent<EnemyBrain>();
            fovLine.positionCount = fovPoints.Length;
            losLine.positionCount = 2;
            AIDebugMode.Changed += Apply;
            Apply(AIDebugMode.Enabled);
        }

        void OnDestroy() => AIDebugMode.Changed -= Apply;

        void Apply(bool on)
        {
            fovLine.gameObject.SetActive(on);
            losLine.gameObject.SetActive(false);
            pathLine.gameObject.SetActive(on);
            label.gameObject.SetActive(on);
        }

        void LateUpdate()
        {
            if (!AIDebugMode.Enabled || brain.Definition == null) return;
            DrawFov();
            DrawLineOfSight();
            DrawPath();
            DrawLabel();
        }

        void DrawFov()
        {
            var perception = brain.Perception;
            Vector3 origin = transform.position + Vector3.up * LineHeight;
            Vector3 forward = transform.forward;
            forward.y = 0f;
            forward.Normalize();
            fovPoints[0] = origin;
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = -perception.FovDeg * 0.5f + perception.FovDeg * i / ArcSegments;
                fovPoints[i + 1] = origin + Quaternion.Euler(0f, angle, 0f) * forward * perception.ViewDistance;
            }
            fovPoints[fovPoints.Length - 1] = origin;
            fovLine.SetPositions(fovPoints);
        }

        void DrawLineOfSight()
        {
            bool seeing = brain.Perception.CanSeePlayer;
            if (losLine.gameObject.activeSelf != seeing) losLine.gameObject.SetActive(seeing);
            if (!seeing) return;
            losLine.SetPosition(0, brain.Perception.EyePosition);
            losLine.SetPosition(1, brain.Perception.LastRayEnd);
        }

        void DrawPath()
        {
            var corners = brain.Motor.PathCorners;
            pathLine.positionCount = corners.Length;
            for (int i = 0; i < corners.Length; i++) pathLine.SetPosition(i, corners[i] + Vector3.up * LineHeight);
        }

        void DrawLabel()
        {
            string mlLine = brain.MLPolicyLabel != null ? $"\n<color=#7FFFD4>{brain.MLPolicyLabel}</color>" : "";
            label.text = $"<mark=#000000AA padding=\"6,6,3,3\">{UtilityDebugFormat.FormatPanel(brain.StateLabel, brain.TargetLabel, brain.Scores)}\n{UtilityDebugFormat.FormatSquad(brain.SquadTactic, brain.LastContext.Role)}\n{UtilityDebugFormat.FormatDifficulty(brain.Difficulty)}{mlLine}</mark>";
            var cam = Camera.main;
            if (cam != null) label.transform.rotation = cam.transform.rotation;
        }

        void OnDrawGizmosSelected()
        {
            var perception = GetComponent<EnemyPerception>();
            if (perception == null) return;
            Gizmos.color = Color.yellow;
            Vector3 origin = transform.position + Vector3.up * LineHeight;
            Vector3 prev = origin;
            for (int i = 0; i <= ArcSegments; i++)
            {
                float angle = -perception.FovDeg * 0.5f + perception.FovDeg * i / ArcSegments;
                Vector3 p = origin + Quaternion.Euler(0f, angle, 0f) * transform.forward * perception.ViewDistance;
                Gizmos.DrawLine(prev, p);
                prev = p;
            }
            Gizmos.DrawLine(prev, origin);
        }
    }
}
