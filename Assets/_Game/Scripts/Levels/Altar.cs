using System;
using Razef.Player;
using UnityEngine;

namespace Razef.Levels
{
    /// <summary>Altar Grimoire — the MathGate interaction point (design doc §5, GDD §6.4).</summary>
    public class Altar : MonoBehaviour
    {
        public float interactRange = 2.5f;
        public GameObject visual;

        PlayerInputReader input;
        Transform player;

        public bool Available { get; private set; }
        public event Action Interacted;

        public bool PlayerInRange
        {
            get
            {
                if (!Available || player == null) return false;
                Vector3 d = player.position - transform.position;
                d.y = 0f;
                return d.magnitude <= interactRange;
            }
        }

        void Awake() => SetAvailable(false);

        public void Bind(PlayerInputReader playerInput, Transform playerTransform)
        {
            input = playerInput;
            player = playerTransform;
        }

        public void SetAvailable(bool available)
        {
            Available = available;
            if (visual != null) visual.SetActive(available);
            foreach (var collider in GetComponentsInChildren<Collider>(true))
                collider.enabled = available;
        }

        void Update()
        {
            // Ignored while any UI pauses the game, so the MathGate can't open underneath the pause menu.
            if (Time.timeScale <= 0f) return;
            if (input != null && PlayerInRange && input.InteractPressed) Interacted?.Invoke();
        }
    }
}
