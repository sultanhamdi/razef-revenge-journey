using Razef.Core;
using Razef.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Crosshair hit marker (spec 2026-12-08 konfirmasi kena §3.2): four short diagonal ticks round the
    /// crosshair. A hit shows them pale for 0.2 s; a kill shows them red and bigger for 0.4 s. A child of the crosshair,
    /// so it hides with it while paused; fades on scaled time.</summary>
    public class HitMarkerView : MonoBehaviour
    {
        public const float Life = 0.2f, KillLife = 0.4f, KillScale = 1.4f;

        public Image[] ticks = new Image[0];
        public Color normalColor = Color.white;
        public Color killColor = Color.red;

        PlayerCombat combat;
        bool killed;
        float life;

        /// <summary>Seconds the marker still shows.</summary>
        public float Remaining { get; private set; }

        public void Bind(GameManager gm)
        {
            Unbind();
            combat = gm != null && gm.Player != null ? gm.Player : null;
            if (combat != null) combat.HitLanded += OnHit;
            Hide();
        }

        void OnDestroy() => Unbind();

        void Unbind()
        {
            if (combat != null) combat.HitLanded -= OnHit;
            combat = null;
        }

        void OnHit(HitInfo hit) => Show(hit.Killed);

        /// <summary>Restarts the marker. A plain hit never cuts short a kill marker that is still showing.</summary>
        public void Show(bool kill)
        {
            if (!kill && killed && Remaining > 0f) return;
            killed = kill;
            life = kill ? KillLife : Life;
            Remaining = life;
            transform.localScale = Vector3.one * (kill ? KillScale : 1f);
            Apply();
        }

        public void Tick(float dt)
        {
            if (Remaining <= 0f) return;
            Remaining = Mathf.Max(0f, Remaining - dt);
            Apply();
        }

        void Update() => Tick(Time.deltaTime);

        void Hide()
        {
            Remaining = 0f;
            killed = false;
            Apply();
        }

        void Apply()
        {
            bool on = Remaining > 0f;
            Color c = killed ? killColor : normalColor;
            c.a = on && life > 0f ? Remaining / life : 0f;
            foreach (var tick in ticks)
            {
                if (tick == null) continue;
                tick.enabled = on;
                tick.color = c;
            }
        }
    }
}
