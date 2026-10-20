using System.Collections.Generic;
using System.Linq;
using Razef.AI;

namespace Razef.Levels
{
    /// <summary>Counts behind the MathGate threat line: melee / ranged totals and the per-type groups in display order.</summary>
    public struct ThreatSummary
    {
        public int Melee;
        public int Ranged;
        /// <summary>Bosses are counted on their own, not as melee (design doc §18).</summary>
        public int Boss;
        /// <summary>Count, enemy id (for the localized name) and its English display name (for the GDD log line).</summary>
        public IReadOnlyList<(int Count, string Id, string Name)> Groups;
    }

    /// <summary>MathGate "Threat Level" line for the next level (design doc §5.3).</summary>
    public static class ThreatEstimate
    {
        public static ThreatSummary Summarize(LevelDefinition level)
        {
            var entries = (level.enemies ?? new EnemyEntry[0]).Where(e => e.count > 0 && e.enemy != null).ToList();
            return new ThreatSummary
            {
                Melee = entries.Where(e => !e.enemy.IsRanged && !IsBoss(e.enemy)).Sum(e => e.count),
                Ranged = entries.Where(e => e.enemy.IsRanged).Sum(e => e.count),
                Boss = entries.Where(e => IsBoss(e.enemy)).Sum(e => e.count),
                Groups = entries
                    .OrderBy(e => BreakdownOrder(e.enemy.archetype))
                    .Select(e => (e.count, e.enemy.id, e.enemy.displayName))
                    .ToList(),
            };
        }

        public static string Format(LevelDefinition level)
        {
            var t = Summarize(level);
            string header = $"Threat Level: {t.Melee} Melee, {t.Ranged} Ranged" + (t.Boss > 0 ? $", {t.Boss} Boss" : "");
            if (t.Groups.Count == 0) return header;
            return $"{header} ({string.Join(", ", t.Groups.Select(g => $"{g.Count} {g.Name}"))})";
        }

        static bool IsBoss(EnemyDefinition enemy) => enemy.archetype == EnemyArchetype.Dragon;

        static int BreakdownOrder(EnemyArchetype archetype) => archetype switch
        {
            EnemyArchetype.Vanguard => 0,
            EnemyArchetype.Flanker => 1,
            _ => 2,
        };
    }
}
