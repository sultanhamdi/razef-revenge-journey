namespace Razef.AI
{
    /// <summary>Agile flanker: Patrol, Search, Flank Position, Backstab (design doc §7.3).</summary>
    public sealed class FlankerScorer : IUtilityScorer
    {
        public void Score(in UtilityContext c, UtilityTuning t, ActionScores into)
        {
            into.Set(ActionId.Patrol, t.patrolScore);
            into.Set(ActionId.Search, SharedScores.Search(c, t));
            bool active = VanguardScorer.IsActive(c.Role);
            into.Set(ActionId.FlankPosition, c.IsAware && active ? t.flankScore : 0f);
            into.Set(ActionId.Reposition, c.IsAware && !active && c.HasSlot ? t.repositionScore : 0f);
            into.Set(ActionId.Backstab, c.InAttackRange && !c.Retreating && HasOpening(c) && c.AttackReady && c.HasAttackToken
                ? t.backstabScore : 0f);
        }

        /// <summary>Behind the player, the player busy swinging at someone else or just dodged (§7.6), or the flank
        /// patience ran out and the feint (if any) is spent.</summary>
        public static bool HasOpening(in UtilityContext c) =>
            c.IsBehindPlayer || c.PlayerBusyWithOther || (c.Player.InOpening && !c.PlayerTargetingMe)
            || (c.FlankPatienceExpired && (c.FeintDone || c.Role == SquadRole.None));
    }
}
