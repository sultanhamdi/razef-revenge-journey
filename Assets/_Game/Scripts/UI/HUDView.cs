using System.Linq;
using Razef.Core;
using Razef.Localization;
using Razef.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>HP bar, dodge cooldown, weapon + buffs (top-left), level / enemies left (top-right), spec §5.6, and the
    /// boss bar (bottom centre) while a boss lives (design doc §18).</summary>
    public class HUDView : MonoBehaviour
    {
        public RectTransform hpFill;
        public TMP_Text hpText;
        public Image weaponSwatch;
        [Tooltip("The current weapon's icon (GDD §7.1); the coloured diamond stands in for a weapon without one.")]
        public Image weaponIcon;
        public TMP_Text weaponText;
        public TMP_Text buffsText;
        [Tooltip("\"Q · Cadangan: Panah\" under the weapon, only with a reserve weapon (spec 2026-12-09).")]
        public TMP_Text reserveText;
        public RectTransform dodgeFill;
        [Tooltip("Block stamina (spec 2026-12-11 §2): shown while blocking or refilling, faded out when full.")]
        public RectTransform staminaFill;
        public CanvasGroup staminaGroup;
        public TMP_Text levelText;
        public TMP_Text enemiesText;
        public GameObject bossPanel;
        public TMP_Text bossName;
        public RectTransform bossFill;
        [Tooltip("Centre crosshair (spec 2026-11-17 §3.6); GameUI hides it while a menu is open.")]
        public GameObject crosshair;
        [Tooltip("Fills around the crosshair while the bow is drawn, pops bright when full (spec 2026-12-11 §1.2).")]
        public UnityEngine.UI.Image drawRing;
        public UnityEngine.UI.Image drawRingTrack;
        public Color drawRingColor = new Color(0.66f, 0.54f, 0.29f);
        public Color drawRingFullColor = new Color(1f, 0.95f, 0.77f);

        ExitGuide exitGuide;
        GameManager game;
        Razef.Player.PlayerCombat boundPlayer;
        float swappedAt = float.NegativeInfinity, fullFor, drawFullAt = -1f;
        Color weaponColor, reserveColor;

        /// <summary>Seconds the stamina bar stays after it fills up again.</summary>
        public const float StaminaLinger = 1f;

        public void Bind(GameManager gm)
        {
            game = gm;
            if (weaponText != null) weaponColor = weaponText.color;
            if (reserveText != null) reserveColor = reserveText.color;
            Watch(gm != null ? gm.Player : null);
        }

        void Watch(Razef.Player.PlayerCombat player)
        {
            if (boundPlayer == player) return;
            if (boundPlayer != null) boundPlayer.Swapped -= OnSwapped;
            boundPlayer = player;
            if (boundPlayer != null) boundPlayer.Swapped += OnSwapped;
        }

        void OnDestroy() => Watch(null);

        void OnSwapped() => swappedAt = Time.time;

        /// <summary>The stamina bar shows while blocking or refilling, and for <see cref="StaminaLinger"/> s after.</summary>
        public static bool ShowStamina(bool blocking, float percent, float fullFor) =>
            blocking || percent < 0.999f || fullFor < StaminaLinger;

        void LateUpdate()
        {
            if (game == null || game.Player == null) return;
            var health = game.Player.Health;
            SetFill(hpFill, health.Percent);
            hpText.text = $"{Mathf.CeilToInt(health.Current)} / {Mathf.RoundToInt(health.Max)}";

            var build = game.Build;
            weaponSwatch.color = build.Weapon.color;
            var icon = build.Weapon.icon;
            if (weaponIcon != null)
            {
                if (weaponIcon.sprite != icon) weaponIcon.sprite = icon;
                weaponIcon.gameObject.SetActive(icon != null);
                weaponSwatch.gameObject.SetActive(icon == null);
            }
            weaponText.text = Loc.WeaponName(build.Weapon);
            if (reserveText != null)
            {
                string reserve = RunText.ReserveLine(build);
                if (reserveText.text != reserve) reserveText.text = reserve;
                if (reserveText.gameObject.activeSelf != (reserve.Length > 0)) reserveText.gameObject.SetActive(reserve.Length > 0);
            }
            string buffs = build.Buffs.Count == 0 ? "" : string.Join("\n", build.Buffs.Select(b => "+ " + Loc.BuffName(b)));
            if (buffsText.text != buffs) buffsText.text = buffs;
            buffsText.gameObject.SetActive(buffs.Length > 0);

            SetFill(dodgeFill, 1f - game.Player.Controller.DodgeCooldownRemaining / PlayerController.DodgeCooldown);

            var block = game.Player.Block;
            if (block != null && staminaFill != null)
            {
                float percent = block.Stamina.Percent;
                fullFor = percent >= 0.999f && !block.IsBlocking ? fullFor + Time.deltaTime : 0f;
                SetFill(staminaFill, percent);
                if (staminaGroup != null)
                {
                    float target = ShowStamina(block.IsBlocking, percent, fullFor) ? 1f : 0f;
                    staminaGroup.alpha = Mathf.MoveTowards(staminaGroup.alpha, target, Time.unscaledDeltaTime * 4f);
                }
            }

            UpdateDrawRing(game.Player);

            // The weapon lines flash on a swap (spec 2026-12-11 §4).
            float flash = Razef.Player.SwapPop.Flash(Time.time - swappedAt);
            weaponText.color = Color.Lerp(weaponColor, Color.white, flash);
            if (reserveText != null) reserveText.color = Color.Lerp(reserveColor, Color.white, flash);

            int level = game.Flow.LevelIndex;
            bool guide = game.Flow.DoorShouldBeOpen && game.levelManager != null
                && game.levelManager.IsConnectedDungeon && level + 1 < game.levelManager.Rooms.Count;
            if (guide && exitGuide == null) exitGuide = new ExitGuide(transform, levelText);
            exitGuide?.Refresh(game, guide);
            levelText.text = level == 0 ? Loc.T("hud.saferoom") : Loc.T("hud.level", level, GameFlow.FinalLevel);
            bool combat = game.Flow.Phase == RunPhase.Combat && game.levelManager.Squad != null;
            enemiesText.gameObject.SetActive(combat);
            if (combat) enemiesText.text = Loc.T("hud.enemies", game.levelManager.Squad.AliveCount);

            var boss = combat ? game.Boss : null;
            if (bossPanel != null && bossPanel.activeSelf != (boss != null)) bossPanel.SetActive(boss != null);
            if (boss != null)
            {
                SetFill(bossFill, boss.Health.Percent);
                string name = Loc.EnemyName(boss.Definition.id, boss.Definition.displayName);
                if (bossName.text != name) bossName.text = name;
            }
        }

        /// <summary>The bow's draw around the crosshair: fills while drawing, pops bright once full (spec 2026-12-11 §1.2).</summary>
        void UpdateDrawRing(Razef.Player.PlayerCombat player)
        {
            if (drawRing == null) return;
            bool drawing = player.IsHolding;
            if (drawRing.gameObject.activeSelf != drawing) drawRing.gameObject.SetActive(drawing);
            if (drawRingTrack != null && drawRingTrack.gameObject.activeSelf != drawing) drawRingTrack.gameObject.SetActive(drawing);
            if (!drawing) { drawFullAt = -1f; return; }
            float draw = player.HoldFraction;
            bool full = DrawRing.IsFull(draw);
            if (full && drawFullAt < 0f) drawFullAt = Time.time;
            else if (!full) drawFullAt = -1f;
            drawRing.fillAmount = DrawRing.Fill(draw);
            drawRing.color = full ? drawRingFullColor : drawRingColor;
            drawRing.rectTransform.localScale = Vector3.one * DrawRing.Scale(full ? Time.time - drawFullAt : -1f);
        }

        static void SetFill(RectTransform fill, float amount)
        {
            if (fill == null) return;
            var max = fill.anchorMax;
            max.x = Mathf.Clamp01(amount);
            fill.anchorMax = max;
        }
    }
}
