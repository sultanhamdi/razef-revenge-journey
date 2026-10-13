using System.Collections.Generic;
using System.Globalization;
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

    /// <summary>"Before → after" lines for a MathGate card (design doc §5.4).</summary>
    public static class StatPreview
    {
        enum Unit { Plain, Percent, Seconds, Degrees }

        struct Row
        {
            public string Label;
            public System.Func<ComputedStats, float> Get;
            public bool LowerIsBetter;
            public Unit Unit;
        }

        static readonly Row[] Rows =
        {
            new Row { Label = "Max HP", Get = s => s.MaxHP },
            new Row { Label = "Damage", Get = s => s.Damage },
            new Row { Label = "Jeda Serang", Get = s => s.AttackCooldown, LowerIsBetter = true, Unit = Unit.Seconds },
            new Row { Label = "Range", Get = s => s.Range },
            new Row { Label = "Move", Get = s => s.MoveSpeed },
            new Row { Label = "Defense", Get = s => s.Defense, Unit = Unit.Percent },
            new Row { Label = "Radius AoE", Get = s => s.AoERadius },
            new Row { Label = "Jeda Cast", Get = s => s.CastDelay, LowerIsBetter = true, Unit = Unit.Seconds },
            new Row { Label = "Proyektil", Get = s => s.ProjectileCount },
            new Row { Label = "Lifesteal", Get = s => s.Lifesteal, Unit = Unit.Percent },
            new Row { Label = "Knockback", Get = s => s.Knockback },
            new Row { Label = "Homing", Get = s => s.HomingAngle, Unit = Unit.Degrees },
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
                    Label = row.Label,
                    Before = Format(b, row.Unit),
                    After = Format(a, row.Unit),
                    IsWorse = row.LowerIsBetter ? a > b : a < b,
                });
            }
            return result;
        }

        /// <summary>Two decimals at most, comma as decimal separator ("30,6").</summary>
        public static string FormatNumber(float value) =>
            value.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',');

        static string Format(float value, Unit unit) => unit switch
        {
            Unit.Percent => FormatNumber(value * 100f) + "%",
            Unit.Seconds => FormatNumber(value) + " s",
            Unit.Degrees => FormatNumber(value) + "°",
            _ => FormatNumber(value),
        };
    }
}
