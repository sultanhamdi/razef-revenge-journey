using System.Collections.Generic;
using System.Linq;
using Razef.Core;
using Razef.Levels;
using Razef.Localization;
using Razef.Progression;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>Copy shown by the in-game UI (spec §5.2–5.4), in the current language (<see cref="Loc"/>); kept
    /// pure so the formats are tested.</summary>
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
            levelIndex <= 0 ? Loc.T("run.saferoom") : Loc.T("run.level", levelIndex, GameFlow.FinalLevel);

        public static string Build(string weapon, IReadOnlyList<string> buffs) =>
            buffs == null || buffs.Count == 0 ? weapon : $"{weapon} + {string.Join(", ", buffs)}";

        /// <summary><c>Level N / 5 · Senjata + buff… · mm:ss</c> under the pause menu.</summary>
        public static string PauseStatus(int levelIndex, string weapon, IReadOnlyList<string> buffs, float seconds) =>
            Level(levelIndex) + Separator + Build(weapon, buffs) + Separator + Clock(seconds);

        public static string Roman(int index) => index >= 0 && index < Numerals.Length ? Numerals[index] : (index + 1).ToString();

        public static string CardKind(ChoiceOption option, PlayerBuild build) =>
            option.Kind == ChoiceKind.Buff
                ? Loc.T("card.buff", Loc.WeaponName(build.Weapon).ToUpperInvariant())
                : Loc.T("card.newweapon");

        public static string CardBenefit(ChoiceOption option, PlayerBuild build) => option.Kind switch
        {
            ChoiceKind.Buff => Loc.BuffBenefit(option.Buff),
            _ => Loc.T(build.IsUnarmed ? "card.take" : "card.switch"),
        };

        /// <summary>A new weapon's cost is the current buffs; with none (or unarmed) there is nothing to lose.</summary>
        public static string CardTradeoff(ChoiceOption option, PlayerBuild build) => option.Kind switch
        {
            ChoiceKind.Buff => Loc.BuffTradeoff(option.Buff),
            _ => build.IsUnarmed || build.Buffs.Count == 0 ? "" : Loc.T("card.oldbuffs"),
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
            string countText = t.Boss > 0 && t.Melee == 0 && t.Ranged == 0
                ? Loc.T("choice.threat.boss", t.Boss)
                : Loc.T("choice.threat", t.Melee, t.Ranged) + (t.Boss > 0 ? "   " + Loc.T("choice.threat.boss", t.Boss) : "");
            string row = $"<color=#{m}>{Loc.T("choice.threat.label")}</color>    <color=#{c}>{countText}</color>";
            if (t.Groups != null && t.Groups.Count > 0)
                row += $"    <color=#{g}>{string.Join(Separator, t.Groups.Select(x => $"{x.Count} {Loc.EnemyName(x.Id, x.Name)}"))}</color>";
            return row;
        }
    }
}
