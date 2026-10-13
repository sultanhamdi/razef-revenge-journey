using UnityEngine;

namespace Razef.AI
{
    /// <summary>Melee tank: Patrol, Search, Chase, Attack (design doc §7.3).</summary>
    public sealed class VanguardScorer : IUtilityScorer
    {
        public void Score(in UtilityContext c, UtilityTuning t, ActionScores into)
        {
            into.Set(ActionId.Patrol, t.patrolScore);
            into.Set(ActionId.Search, SharedScores.Search(c, t));
            into.Set(ActionId.Chase, c.IsAware ? t.chaseBase + t.chaseAggressionWeight * Aggression(c.Player, t) : 0f);
            into.Set(ActionId.Attack, c.InAttackRange && c.CanSeePlayer && c.HasAttackToken ? t.attackScore : 0f);
        }

        /// <summary>Rises when the player's defense is low, falls when the player hits hard.</summary>
        public static float Aggression(in PlayerSnapshot p, UtilityTuning t)
        {
            float lowDefenseBonus = Mathf.Clamp01((t.lowDefPivot - p.Defense) / t.lowDefRange) * t.lowDefMaxBonus;
            float highDamagePenalty = Mathf.Clamp01((p.Damage - t.highDmgPivot) / t.highDmgRange) * t.highDmgMaxPenalty;
            return 0.5f + lowDefenseBonus - highDamagePenalty;
        }

        /// <summary>Keep a safe distance from a dangerous melee player until their attack is on cooldown.</summary>
        public static bool ShouldHold(in UtilityContext c, UtilityTuning t) =>
            c.Player.IsMelee && Aggression(c.Player, t) < t.holdAggressionThreshold && c.Player.AttackCooldownRemaining <= 0f;
    }

    static class SharedScores
    {
        /// <summary>Line of sight lost but the position is remembered (own memory or a squad report) — go look.</summary>
        public static float Search(in UtilityContext c, UtilityTuning t) =>
            c.HasMemory && !c.CanSeePlayer ? t.searchScore : 0f;
    }
}
