using Razef.Combat;
using Razef.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>The player's hit feedback (spec 2026-12-01 §3.1): a red diamond on a ring round the crosshair pointing at
    /// where the hit came from (up = in front of the camera), a red edge flash scaled by the damage, a short camera shake,
    /// and a slow red pulse while HP is low. Only damage above 0; scaled time, so it freezes with the game.</summary>
    public class HitFeedbackView : MonoBehaviour
    {
        public const float IndicatorLife = 0.8f, FlashLife = 0.4f, FlashMaxAlpha = 0.6f, ShakeDuration = 0.2f;
        public const float ShakeMin = 0.05f, ShakeMax = 0.15f, RingRadius = 70f;

        public Image vignette;
        [Tooltip("Pooled direction diamonds, children of a ring centred on the crosshair.")]
        public RectTransform[] indicators;

        GameManager game;
        Health health;
        float[] angles, life;
        Vector3[] sources;
        bool[] hasSource;
        Graphic[] indicatorGraphics;
        float flash;

        public void Bind(GameManager gm)
        {
            game = gm;
            health = gm.Player != null ? gm.Player.Health : null;
            if (health != null) health.Damaged += OnDamaged;
            angles = new float[indicators.Length];
            life = new float[indicators.Length];
            sources = new Vector3[indicators.Length];
            hasSource = new bool[indicators.Length];
            indicatorGraphics = new Graphic[indicators.Length];
            for (int i = 0; i < indicators.Length; i++)
            {
                indicatorGraphics[i] = indicators[i].GetComponent<Graphic>();
                indicators[i].gameObject.SetActive(false);
            }
            SetVignette(0f);
        }

        void OnDestroy()
        {
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnDamaged(DamageInfo info, float dealt)
        {
            if (dealt <= 0f || game == null) return;
            float intensity = HitFeedbackMath.Intensity(dealt, health.Max);
            flash = Mathf.Max(flash, intensity * FlashMaxAlpha);
            if (!HitFeedbackMath.PointsAndShakes(info)) return;
            float yaw = game.cameraFollow != null ? game.cameraFollow.Yaw : game.Player.transform.eulerAngles.y;
            float? angle = HitFeedbackMath.ScreenAngle(game.Player.transform.position, info.SourcePosition, yaw);
            if (angle.HasValue)
            {
                int slot = HitFeedbackMath.SlotFor(angle.Value, angles, life);
                angles[slot] = angle.Value;
                life[slot] = IndicatorLife;
                sources[slot] = info.SourcePosition;
                hasSource[slot] = true;
                var c = indicatorGraphics[slot].color; // full at once, even if this view's Update already ran this frame
                c.a = 1f;
                indicatorGraphics[slot].color = c;
                Place(indicators[slot], angle.Value);
            }
            if (game.cameraFollow != null) game.cameraFollow.Shake(Mathf.Lerp(ShakeMin, ShakeMax, intensity), ShakeDuration);
        }

        /// <summary>Puts a diamond on the ring at <paramref name="angle"/> (clockwise from up), its long axis pointing out.</summary>
        static void Place(RectTransform indicator, float angle)
        {
            float rad = angle * Mathf.Deg2Rad;
            indicator.anchoredPosition = new Vector2(Mathf.Sin(rad), Mathf.Cos(rad)) * RingRadius;
            indicator.localRotation = Quaternion.Euler(0f, 0f, -angle);
            indicator.gameObject.SetActive(true);
        }

        void Update()
        {
            if (game == null || indicators == null) return;
            // Paused (menus, choice panel, end screens): the crosshair is hidden, so is all of this; it resumes as it was.
            bool paused = Time.timeScale <= 0f;
            var ring = indicators[0].parent.gameObject;
            if (ring.activeSelf == paused) ring.SetActive(!paused);
            if (paused)
            {
                if (vignette != null) vignette.enabled = false;
                return;
            }
            float dt = Time.deltaTime;
            float yaw = game.cameraFollow != null ? game.cameraFollow.Yaw : game.Player.transform.eulerAngles.y;
            bool alive = health != null && !health.IsDead;
            for (int i = 0; i < indicators.Length; i++)
            {
                if (!alive) life[i] = 0f;
                if (life[i] <= 0f)
                {
                    if (indicators[i].gameObject.activeSelf) indicators[i].gameObject.SetActive(false);
                    continue;
                }
                // Keep pointing at the source as the camera turns (turning toward the threat moves the diamond up).
                float? now = hasSource[i] ? HitFeedbackMath.ScreenAngle(game.Player.transform.position, sources[i], yaw) : null;
                if (now.HasValue)
                {
                    angles[i] = now.Value;
                    Place(indicators[i], now.Value);
                }
                life[i] = Mathf.Max(0f, life[i] - dt);
                var c = indicatorGraphics[i].color;
                c.a = life[i] / IndicatorLife;
                indicatorGraphics[i].color = c;
                if (life[i] <= 0f) indicators[i].gameObject.SetActive(false);
            }
            flash = Mathf.Max(0f, flash - dt * FlashMaxAlpha / FlashLife);
            float low = alive ? HitFeedbackMath.LowHpAlpha(health.Percent, Time.time) : 0f;
            SetVignette(alive ? Mathf.Max(flash, low) : 0f);
        }

        void SetVignette(float alpha)
        {
            if (vignette == null) return;
            var c = vignette.color;
            c.a = alpha;
            vignette.color = c;
            vignette.enabled = alpha > 0.001f;
        }
    }
}
