using UnityEngine;

namespace Razef.AI
{
    /// <summary>Ranged sniper: Patrol, Search, Shoot, Take Cover, Flee (design doc §7.3).</summary>
    public sealed class ShooterScorer : IUtilityScorer
    {
        public void Score(in UtilityContext c, UtilityTuning t, ActionScores into)
        {
            into.Set(ActionId.Patrol, t.patrolScore);
            into.Set(ActionId.Search, SharedScores.Search(c, t));
            into.Set(ActionId.Shoot, c.CanSeePlayer && c.DistanceToPlayer <= c.AttackRange
                ? t.shootScore * (0.5f + 0.5f * c.SelfHpPercent)
                : 0f);
            into.Set(ActionId.TakeCover, TakeCover(c, t));
            into.Set(ActionId.Flee, c.IsAware && c.DistanceToPlayer < t.fleeDistance && !c.FleeBlocked ? t.fleeScore : 0f);
            // Lost sight: move to the tactician's firing slot beside the Anchor instead of walking to the last known
            // position (design doc §7.6). Beats Search (0.5).
            into.Set(ActionId.Reposition, c.IsAware && !c.CanSeePlayer && c.HasSlot && c.Role == SquadRole.Support
                ? t.repositionScore - 0.05f : 0f);
        }

        static float TakeCover(in UtilityContext c, UtilityTuning t)
        {
            if (!c.IsAware || !c.HasValidCover) return 0f;
            float lowHp = c.SelfHpPercent < t.coverLowHpThreshold ? 1f - c.SelfHpPercent : 0f;
            float meleeApproaching = c.Player.IsMelee && c.DistanceToPlayer < t.coverMeleeDistance && c.PlayerApproaching
                ? t.coverMeleeScore
                : 0f;
            float score = Mathf.Max(lowHp, meleeApproaching);
            return c.CoverFatigued ? score * t.coverFatigueMultiplier : score;
        }
    }
}
