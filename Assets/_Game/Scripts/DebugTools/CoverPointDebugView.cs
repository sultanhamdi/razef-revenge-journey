using Razef.Levels;
using Razef.Player;
using UnityEngine;

namespace Razef.DebugTools
{
    /// <summary>F1 marker on a cover point: green while hidden from the player, red while exposed.</summary>
    [RequireComponent(typeof(CoverPoint))]
    public class CoverPointDebugView : MonoBehaviour
    {
        const float RecheckInterval = 0.2f;
        const float ChestHeight = 1.2f;

        public Renderer marker;
        public Material hiddenMaterial;
        public Material exposedMaterial;

        CoverPoint cover;
        PlayerCombat player;
        float nextCheck;

        void Awake()
        {
            cover = GetComponent<CoverPoint>();
            AIDebugMode.Changed += Apply;
            Apply(AIDebugMode.Enabled);
        }

        void OnDestroy() => AIDebugMode.Changed -= Apply;

        void Apply(bool on) => marker.gameObject.SetActive(on);

        void LateUpdate()
        {
            if (!AIDebugMode.Enabled || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + RecheckInterval;
            if (player == null) player = FindAnyObjectByType<PlayerCombat>();
            if (player == null) return;
            bool hidden = cover.IsHiddenFrom(player.transform.position + Vector3.up * ChestHeight);
            marker.sharedMaterial = hidden ? hiddenMaterial : exposedMaterial;
        }
    }
}
