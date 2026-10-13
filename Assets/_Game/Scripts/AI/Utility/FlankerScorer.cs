namespace Razef.AI
{
    /// <summary>Agile flanker: Patrol, Search, Flank Position, Backstab (design doc §7.3).</summary>
    public sealed class FlankerScorer : IUtilityScorer
    {
        public void Score(in UtilityContext c, UtilityTuning t, ActionScores into)
        {
            into.Set(ActionId.Patrol, t.patrolScore);
            into.Set(ActionId.Search, SharedScores.Search(c, t));
            into.Set(ActionId.FlankPosition, c.IsAware ? t.flankScore : 0f);
            into.Set(ActionId.Backstab, c.InAttackRange && c.IsBehindPlayer && c.AttackReady && c.HasAttackToken ? t.backstabScore : 0f);
        }
    }
}
