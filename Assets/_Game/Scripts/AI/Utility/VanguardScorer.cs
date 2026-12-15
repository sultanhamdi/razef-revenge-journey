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
            bool active = IsActive(c.Role);
            bool canAttack = c.InAttackRange && c.CanSeePlayer && c.HasAttackToken && OpeningAllowsAttack(c);
            float chaseScore = c.IsAware && active ? t.chaseBase + t.chaseAggressionWeight * Aggression(c.Player, t) : 0f;
            // Prevent a Chase + hysteresis tie (e.g., 0.8 + 0.1 == 0.9 vs low-defense player) from blocking Attack.
            if (canAttack) chaseScore = Mathf.Min(chaseScore, Mathf.Max(0f, t.attackScore - t.hysteresis - 0.05f));
            into.Set(ActionId.Chase, chaseScore);
            into.Set(ActionId.Reposition, c.IsAware && !active && c.HasSlot ? t.repositionScore : 0f);
            into.Set(ActionId.Attack, canAttack ? t.attackScore : 0f);
        }

        /// <summary>Anchor/Pincer close in; Reserve and Regroup hold their slot (design doc §7.6). None = no tactician.</summary>
        public static bool IsActive(SquadRole role) => role == SquadRole.None || role == SquadRole.Anchor || role == SquadRole.Pincer;

        /// <summary>Bait &amp; Punish: the active members only swing into an opening (the player just attacked or
        /// dodged, or is busy with someone else), or once bait patience expires against a stationary player.</summary>
        public static bool OpeningAllowsAttack(in UtilityContext c) =>
            c.Tactic != SquadTactic.BaitPunish || !IsActive(c.Role) || c.Role == SquadRole.None
            || c.Player.InOpening || c.PlayerBusyWithOther || c.BaitPatienceExpired;

        /// <summary>Rises when the player's defense is low, falls when the player hits hard.</summary>
        public static float Aggression(in PlayerSnapshot p, UtilityTuning t)
        {
            float lowDefenseBonus = Mathf.Clamp01((t.lowDefPivot - p.Defense) / t.lowDefRange) * t.lowDefMaxBonus;
            float highDamagePenalty = Mathf.Clamp01((p.Damage - t.highDmgPivot) / t.highDmgRange) * t.highDmgMaxPenalty;
            return 0.5f + lowDefenseBonus - highDamagePenalty;
        }

        /// <summary>Keep a safe distance from a dangerous melee player until their attack is on cooldown.
        /// <para>Bait &amp; Punish Anchor: dance just outside the player's reach to draw a swing, then punish (§7.6).</para></summary>
        public static bool ShouldHold(in UtilityContext c, UtilityTuning t) =>
            !c.BaitPatienceExpired && (
                (c.Player.IsMelee && Aggression(c.Player, t) < t.holdAggressionThreshold && c.Player.AttackCooldownRemaining <= 0f)
                || (c.Tactic == SquadTactic.BaitPunish && c.Role == SquadRole.Anchor && !c.Player.InOpening && !c.PlayerBusyWithOther));
    }

    static class SharedScores
    {
        /// <summary>Line of sight lost but the position is remembered (own memory or a squad report) — go look.</summary>
        public static float Search(in UtilityContext c, UtilityTuning t) =>
            c.HasMemory && !c.CanSeePlayer ? t.searchScore : 0f;
    }
}
