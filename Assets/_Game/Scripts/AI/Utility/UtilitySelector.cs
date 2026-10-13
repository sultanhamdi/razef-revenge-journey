namespace Razef.AI
{
    public static class UtilitySelector
    {
        /// <summary>Highest score wins; the current action gets +hysteresis (only while it still scores above 0)
        /// so the state doesn't flicker. Ties keep the current action; nothing above 0 means Patrol.</summary>
        public static ActionId Pick(ActionScores scores, ActionId current, float hysteresis)
        {
            ActionId best = ActionId.Patrol;
            float bestScore = 0f;
            bool currentSeen = false;

            float Adjusted(ActionId id, float raw) => raw > 0f && id == current ? raw + hysteresis : raw;

            // The current action is considered first so ties keep it.
            foreach (var (id, raw) in scores.Entries)
            {
                if (id != current) continue;
                currentSeen = true;
                float s = Adjusted(id, raw);
                if (s > bestScore) { best = id; bestScore = s; }
            }
            foreach (var (id, raw) in scores.Entries)
            {
                if (currentSeen && id == current) continue;
                float s = Adjusted(id, raw);
                if (s > bestScore) { best = id; bestScore = s; }
            }
            return best;
        }
    }
}
