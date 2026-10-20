using UnityEngine;

namespace Razef.AI
{
    /// <summary>Level 6 boss (design doc §18): Patrol, Search, Chase and three strikes, each scored from the player's
    /// current build. The wing gust answers a hard-hitting melee build up close, the fire breath a ranged one keeping
    /// distance, and the claw presses harder the lower the player's HP.</summary>
    public sealed class DragonScorer : IUtilityScorer
    {
        public void Score(in UtilityContext c, UtilityTuning t, ActionScores into)
        {
            into.Set(ActionId.Patrol, t.patrolScore);
            into.Set(ActionId.Search, SharedScores.Search(c, t));
            into.Set(ActionId.Chase, c.IsAware ? t.dragonChaseScore : 0f);

            bool sees = c.CanSeePlayer;
            float d = c.DistanceToPlayer;
            into.Set(ActionId.DragonClaw, sees && c.ClawReady && d <= c.ClawRange
                ? t.clawScore + t.clawLowHpBonus * (1f - c.Player.HpPercent) : 0f);
            into.Set(ActionId.FireBreath, sees && c.BreathReady && d <= c.BreathRange
                ? t.breathScore + (c.Player.IsMelee ? 0f : t.breathRangedBonus) + (d > c.ClawRange ? t.breathDistanceBonus : 0f) : 0f);
            into.Set(ActionId.WingGust, sees && c.GustReady && d <= c.GustRange
                ? t.gustScore + t.gustMeleeBonus * MeleeThreat(c.Player, t) : 0f);
        }

        /// <summary>0 for a ranged or soft-hitting player, 1 for a melee build hitting at <c>gustDamagePivot</c> or more.</summary>
        public static float MeleeThreat(in PlayerSnapshot p, UtilityTuning t) =>
            p.IsMelee ? Mathf.Clamp01((p.Damage - t.gustDamageFloor) / (t.gustDamagePivot - t.gustDamageFloor)) : 0f;
    }
}
