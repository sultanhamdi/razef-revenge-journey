using System;
using System.Text;
using Razef.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Razef.UI
{
    /// <summary>One MathGate / Safe Room card: key, name, kind, benefit, trade-off (red) and before → after stats.</summary>
    public class ChoiceCardView : MonoBehaviour
    {
        public const string BetterColor = "#6BD66B";
        public const string WorseColor = "#E85A5A";

        public Button button;
        public Image accent;
        public TMP_Text keyText;
        public TMP_Text nameText;
        public TMP_Text kindText;
        public TMP_Text benefitText;
        public TMP_Text tradeoffText;
        public TMP_Text statsText;

        Action onClick;

        void Awake() => button.onClick.AddListener(() => onClick?.Invoke());

        public void Set(int index, ChoiceOption option, PlayerBuild build, Action clicked)
        {
            onClick = clicked;
            keyText.text = $"[{index + 1}]";
            nameText.text = option.DisplayName;

            if (option.Kind == ChoiceKind.NewWeapon)
            {
                kindText.text = "Senjata Baru";
                benefitText.text = build.IsUnarmed ? "Ambil senjata ini" : "Ganti senjata (buff lama hilang)";
                tradeoffText.text = "";
                accent.color = option.Weapon.color;
            }
            else
            {
                kindText.text = "Buff";
                benefitText.text = option.Buff.benefitText;
                tradeoffText.text = $"<color={WorseColor}>{option.Buff.tradeoffText}</color>";
                accent.color = build.Weapon.color;
            }

            var sb = new StringBuilder();
            foreach (var d in StatPreview.Diff(build.Stats, ChoiceGenerator.Preview(build, option)))
                sb.AppendLine($"<color={(d.IsWorse ? WorseColor : BetterColor)}>{d.Label} {d.Before} → {d.After}</color>");
            statsText.text = sb.ToString();
        }
    }
}
