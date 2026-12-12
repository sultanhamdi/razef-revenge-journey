using System.Collections.Generic;
using Razef.Localization;
using Razef.Stats;
using UnityEngine;

namespace Razef.Progression
{
    public struct StatDelta
    {
        public string Label;
        public string Before;
        public string After;
        public bool IsWorse;
    }

    /// <summary>One line of the inventory's stat sheet.</summary>
    public struct StatLine
    {
        public string Label;
        public string Value;
        /// <summary>Against the same weapon without buffs: +1 better, −1 worse, 0 the same.</summary>
        public int Change;
    }

    /// <summary>"Before → after" lines for a MathGate card (design doc §5.4), in the current language.</summary>
    public static class StatPreview
    {
        enum Unit { Plain, Percent, Seconds, Degrees }

        struct Row
        {
            public string Key;
            public System.Func<ComputedStats, float> Get;
            public bool LowerIsBetter;
            public Unit Unit;
        }

        static readonly Row[] Rows =
        {
            new Row { Key = "stat.max_hp", Get = s => s.MaxHP },
            new Row { Key = "stat.damage", Get = s => s.Damage },
            new Row { Key = "stat.attack_delay", Get = s => s.AttackCooldown, LowerIsBetter = true, Unit = Unit.Seconds },
            new Row { Key = "stat.range", Get = s => s.Range },
            new Row { Key = "stat.move", Get = s => s.MoveSpeed },
            new Row { Key = "stat.defense", Get = s => s.Defense, Unit = Unit.Percent },
            new Row { Key = "stat.aoe", Get = s => s.AoERadius },
            new Row { Key = "stat.cast_delay", Get = s => s.CastDelay, LowerIsBetter = true, Unit = Unit.Seconds },
            new Row { Key = "stat.projectiles", Get = s => s.ProjectileCount },
            new Row { Key = "stat.lifesteal", Get = s => s.Lifesteal, Unit = Unit.Percent },
            new Row { Key = "stat.knockback", Get = s => s.Knockback },
            new Row { Key = "stat.homing", Get = s => s.HomingAngle, Unit = Unit.Degrees },
        };

        public static List<StatDelta> Diff(ComputedStats before, ComputedStats after)
        {
            var result = new List<StatDelta>();
            foreach (var row in Rows)
            {
                float b = row.Get(before), a = row.Get(after);
                if (Mathf.Abs(a - b) <= 1e-4f) continue;
                result.Add(new StatDelta
                {
                    Label = Loc.T(row.Key),
                    Before = Format(b, row.Unit),
                    After = Format(a, row.Unit),
                    IsWorse = row.LowerIsBetter ? a > b : a < b,
                });
            }
            return result;
        }

        /// <summary>Every stat that matters for a build (spec 2026-12-12), compared with its weapon without buffs. Stats
        /// that are zero in both (no lifesteal, no AoE…) and a single projectile are left out.</summary>
        public static List<StatLine> Sheet(ComputedStats stats, ComputedStats plain)
        {
            var result = new List<StatLine>();
            foreach (var row in Rows)
            {
                float v = row.Get(stats), p = row.Get(plain);
                float quiet = row.Key == "stat.projectiles" ? 1f : 0f;
                if (Mathf.Abs(v - quiet) <= 1e-4f && Mathf.Abs(p - quiet) <= 1e-4f) continue;
                bool same = Mathf.Abs(v - p) <= 1e-4f;
                result.Add(new StatLine
                {
                    Label = Loc.T(row.Key),
                    Value = row.Key == "stat.range" && v >= WeaponDefinition.UnlimitedRange ? Loc.T("stat.unlimited") : Format(v, row.Unit),
                    Change = same ? 0 : (v > p) != row.LowerIsBetter ? 1 : -1,
                });
            }
            return result;
        }

        /// <summary>Two decimals at most, in the current language's decimal mark ("30,6" / "30.6").</summary>
        public static string FormatNumber(float value) => Loc.Number(value);

        static string Format(float value, Unit unit) => unit switch
        {
            Unit.Percent => FormatNumber(value * 100f) + "%",
            Unit.Seconds => FormatNumber(value) + " s",
            Unit.Degrees => FormatNumber(value) + "°",
            _ => FormatNumber(value),
        };
    }
}
