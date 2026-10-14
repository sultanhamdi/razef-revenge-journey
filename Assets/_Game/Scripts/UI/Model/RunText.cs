using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Levels;
using Razef.Progression;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>Copy shown by the in-game UI (spec §5.2–5.4), kept pure so the formats are tested.</summary>
    public static class RunText
    {
        public const string Separator = " · ";
        public const string Arrow = "→";

        static readonly string[] Numerals = { "I", "II", "III", "IV", "V", "VI" };

        public static string Clock(float seconds)
        {
            int s = Mathf.Max(0, Mathf.FloorToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }

        public static string Level(int levelIndex) =>
            levelIndex <= 0 ? "Safe Room" : $"Level {levelIndex} / {GameFlow.FinalLevel}";

        public static string Build(string weapon, IReadOnlyList<string> buffs) =>
            buffs == null || buffs.Count == 0 ? weapon : $"{weapon} + {string.Join(", ", buffs)}";

        /// <summary><c>Level N / 5 · Senjata + buff… · mm:ss</c> under the pause menu.</summary>
        public static string PauseStatus(int levelIndex, string weapon, IReadOnlyList<string> buffs, float seconds) =>
            Level(levelIndex) + Separator + Build(weapon, buffs) + Separator + Clock(seconds);

        public static string Roman(int index) => index >= 0 && index < Numerals.Length ? Numerals[index] : (index + 1).ToString();

        public static string CardKind(ChoiceOption option, PlayerBuild build) =>
            option.Kind == ChoiceKind.Buff ? "BUFF" + Separator + build.Weapon.displayName.ToUpperInvariant() : "SENJATA BARU";

        public static string CardBenefit(ChoiceOption option, PlayerBuild build) => option.Kind switch
        {
            ChoiceKind.Buff => option.Buff.benefitText,
            _ => build.IsUnarmed ? "Ambil senjata ini" : "Ganti senjata",
        };

        /// <summary>A new weapon's cost is the current buffs; with none (or unarmed) there is nothing to lose.</summary>
        public static string CardTradeoff(ChoiceOption option, PlayerBuild build) => option.Kind switch
        {
            ChoiceKind.Buff => option.Buff.tradeoffText,
            _ => build.IsUnarmed || build.Buffs.Count == 0 ? "" : "Buff lama hilang",
        };

        /// <summary>One line per changed stat: <c>Label lama → baru</c>, better in <paramref name="better"/>.</summary>
        public static string Stats(IEnumerable<StatDelta> deltas, Color better, Color worse)
        {
            string up = ColorUtility.ToHtmlStringRGB(better), down = ColorUtility.ToHtmlStringRGB(worse);
            return string.Join("\n", deltas.Select(d => $"<color=#{(d.IsWorse ? down : up)}>{d.Label} {d.Before} {Arrow} {d.After}</color>"));
        }

        /// <summary>"Ancaman berikutnya   N Melee   N Ranged   2 Vanguard · 1 Shooter" (the view upper-cases it).</summary>
        public static string ThreatRow(ThreatSummary t, Color muted, Color counts, Color groups)
        {
            string m = ColorUtility.ToHtmlStringRGB(muted), c = ColorUtility.ToHtmlStringRGB(counts), g = ColorUtility.ToHtmlStringRGB(groups);
            string row = $"<color=#{m}>Ancaman berikutnya</color>    <color=#{c}>{t.Melee} Melee   {t.Ranged} Ranged</color>";
            if (t.Groups != null && t.Groups.Count > 0)
                row += $"    <color=#{g}>{string.Join(Separator, t.Groups.Select(x => $"{x.Count} {x.Name}"))}</color>";
            return row;
        }
    }
}
