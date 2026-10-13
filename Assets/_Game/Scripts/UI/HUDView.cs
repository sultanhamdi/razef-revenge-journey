using System.Linq;
using Razef.Core;
using Razef.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>HP bar, weapon, buffs, dodge cooldown, level and enemies left (design doc §8).</summary>
    public class HUDView : MonoBehaviour
    {
        public RectTransform hpFill;
        public TMP_Text hpText;
        public Image weaponSwatch;
        public TMP_Text weaponText;
        public TMP_Text buffsText;
        public RectTransform dodgeFill;
        public TMP_Text levelText;
        public TMP_Text enemiesText;

        GameManager game;

        public void Bind(GameManager gm) => game = gm;

        void LateUpdate()
        {
            if (game == null || game.Player == null) return;
            var health = game.Player.Health;
            SetFill(hpFill, health.Percent);
            hpText.text = $"{Mathf.CeilToInt(health.Current)}/{Mathf.RoundToInt(health.Max)}";

            var build = game.Build;
            weaponSwatch.color = build.Weapon.color;
            weaponText.text = build.Weapon.displayName;
            buffsText.text = build.Buffs.Count == 0 ? "" : string.Join("\n", build.Buffs.Select(b => "• " + b.displayName));

            SetFill(dodgeFill, 1f - game.Player.Controller.DodgeCooldownRemaining / PlayerController.DodgeCooldown);

            int level = game.Flow.LevelIndex;
            levelText.text = level == 0 ? "Safe Room" : $"Level {level}/{GameFlow.FinalLevel}";
            bool combat = game.Flow.Phase == RunPhase.Combat && game.levelManager.Squad != null;
            enemiesText.gameObject.SetActive(combat);
            if (combat) enemiesText.text = $"Musuh: {game.levelManager.Squad.AliveCount}";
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
