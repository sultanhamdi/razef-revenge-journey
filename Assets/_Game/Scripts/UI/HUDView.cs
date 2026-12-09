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
        public TMP_Text levelText;
        public TMP_Text enemiesText;
        public GameObject bossPanel;
        public TMP_Text bossName;
        public RectTransform bossFill;
        [Tooltip("Centre crosshair (spec 2026-11-17 §3.6); GameUI hides it while a menu is open.")]
        public GameObject crosshair;

        GameManager game;

        public void Bind(GameManager gm) => game = gm;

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

            int level = game.Flow.LevelIndex;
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

        static void SetFill(RectTransform fill, float amount)
        {
            if (fill == null) return;
            var max = fill.anchorMax;
            max.x = Mathf.Clamp01(amount);
            fill.anchorMax = max;
        }
    }
}
