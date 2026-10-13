using System;
using Razef.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>Victory / Game Over screen with run stats and the Bare-Hand Run banner (design doc §3.2, §8).</summary>
    public class EndScreenView : MonoBehaviour
    {
        public GameObject root;
        public TMP_Text titleText;
        public TMP_Text statsText;
        public GameObject bareHandBanner;
        public Button restartButton;

        Action onRestart;
        ModalStack modals;

        public bool IsOpen => root.activeSelf;

        public void Bind(ModalStack modalStack) => modals = modalStack;

        void Awake()
        {
            restartButton.onClick.AddListener(() => onRestart?.Invoke());
            root.SetActive(false);
        }

        public void Show(RunSummary summary, Action restart)
        {
            onRestart = restart;
            titleText.text = summary.Victory ? "VICTORY" : "GAME OVER";
            titleText.color = summary.Victory ? new Color(1f, 0.85f, 0.3f) : new Color(0.9f, 0.3f, 0.3f);
            int seconds = Mathf.FloorToInt(summary.PlayTime);
            string buffs = summary.BuffNames == null || summary.BuffNames.Length == 0 ? "" : " + " + string.Join(", ", summary.BuffNames);
            statsText.text = $"Waktu: {seconds / 60:00}:{seconds % 60:00}\nKill: {summary.Kills}\nBuild: {summary.WeaponName}{buffs}";
            bareHandBanner.SetActive(summary.BareHandRun);
            root.SetActive(true);
            if (modals != null) modals.Open(this);
            else Time.timeScale = 0f;
        }
    }
}
