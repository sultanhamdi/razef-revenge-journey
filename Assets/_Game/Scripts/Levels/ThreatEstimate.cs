using System.Collections.Generic;
using System.Linq;
using Razef.AI;

namespace Razef.Levels
{
    /// <summary>MathGate "Threat Level" line for the next level (design doc §5.3).</summary>
    public static class ThreatEstimate
    {
        public static string Format(LevelDefinition level)
        {
            var entries = (level.enemies ?? new EnemyEntry[0]).Where(e => e.count > 0 && e.enemy != null).ToList();
            int melee = entries.Where(e => !e.enemy.IsRanged).Sum(e => e.count);
            int ranged = entries.Where(e => e.enemy.IsRanged).Sum(e => e.count);
            string header = $"Threat Level: {melee} Melee, {ranged} Ranged";
            if (entries.Count == 0) return header;

            var breakdown = entries
                .OrderBy(e => BreakdownOrder(e.enemy.archetype))
                .Select(e => $"{e.count} {e.enemy.displayName}");
            return $"{header} ({string.Join(", ", breakdown)})";
        }

        static int BreakdownOrder(EnemyArchetype archetype) => archetype switch
        {
            EnemyArchetype.Vanguard => 0,
            EnemyArchetype.Flanker => 1,
            _ => 2,
        };
    }
}
