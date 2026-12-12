using System;
using UnityEngine;
using UnityEngine.AI;

namespace Razef.Levels
{
    /// <summary>Room door: the panel slides into the floor with Vector3.Lerp; walking through the open doorway into the
    /// pass zone fires <see cref="PlayerPassed"/> once.</summary>
    public class Door : MonoBehaviour
    {
        const float OpenDuration = 0.6f;

        public Transform panel;
        public Vector3 openOffset = new Vector3(0f, -3.2f, 0f);
        public bool startOpen;
        [Tooltip("Door-local box beyond the doorway that counts as 'passed through'.")]
        public Bounds passZone = new Bounds(new Vector3(0f, 1f, 1.5f), new Vector3(3f, 2f, 1.5f));

        Vector3 closedLocal;
        float openAmount;
        Transform player;
        bool playerInZone;
        NavMeshObstacle navObstacle;

        public bool IsOpen { get; private set; }
        public event Action PlayerPassed;

        void Awake()
        {
            ConfigurePanel(panel, startOpen);
        }

        public void Bind(Transform playerTransform) => player = playerTransform;

        public void ConfigurePanel(Transform doorPanel, bool opened)
        {
            panel = doorPanel;
            navObstacle = panel != null ? panel.GetComponent<NavMeshObstacle>() : null;
            closedLocal = panel != null ? panel.localPosition : Vector3.zero;
            IsOpen = opened;
            openAmount = opened ? 1f : 0f;
            ApplyPanel();
        }

        public void Open()
        {
            IsOpen = true;
            if (navObstacle == null && panel != null) navObstacle = panel.GetComponent<NavMeshObstacle>();
            if (navObstacle != null) navObstacle.enabled = false;
        }

        public void Close()
        {
            IsOpen = false;
            if (navObstacle == null && panel != null) navObstacle = panel.GetComponent<NavMeshObstacle>();
            if (navObstacle != null) navObstacle.enabled = true;
        }

        void Update()
        {
            float target = IsOpen ? 1f : 0f;
            if (!Mathf.Approximately(openAmount, target))
            {
                openAmount = Mathf.MoveTowards(openAmount, target, Time.deltaTime / OpenDuration);
                ApplyPanel();
            }

            if (player == null) return;
            bool inZone = passZone.Contains(transform.InverseTransformPoint(player.position + Vector3.up));
            if (inZone && !playerInZone && IsOpen && openAmount >= 0.99f) PlayerPassed?.Invoke();
            playerInZone = inZone;
        }

        void ApplyPanel()
        {
            if (panel != null) panel.localPosition = Vector3.Lerp(closedLocal, closedLocal + openOffset, openAmount);
            if (navObstacle == null && panel != null) navObstacle = panel.GetComponent<NavMeshObstacle>();
            if (navObstacle != null) navObstacle.enabled = !IsOpen;
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0f, 1f, 0f, 0.3f);
            Gizmos.DrawCube(passZone.center, passZone.size);
        }
    }
}
