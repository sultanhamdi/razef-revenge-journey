namespace Razef.AI
{
    public interface IUtilityScorer
    {
        void Score(in UtilityContext c, UtilityTuning t, ActionScores into);
    }
}
