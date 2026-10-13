using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class ShooterScorerTests
    {
        static readonly UtilityTuning T = new UtilityTuning();

        static ActionScores Score(UtilityContext c)
        {
            var s = new ActionScores();
            new ShooterScorer().Score(c, T, s);
            return s;
        }

        static UtilityContext Seeing(float distance, float selfHp = 1f) => new UtilityContext
        {
            IsAware = true, CanSeePlayer = true, DistanceToPlayer = distance, AttackRange = 12f, SelfHpPercent = selfHp,
            Player = new PlayerSnapshot { IsMelee = false, HpPercent = 1f },
        };

        static UtilityContext MeleeApproaching(float distance, bool approaching = true, bool cover = true, float selfHp = 1f)
        {
            var c = Seeing(distance, selfHp);
            c.Player.IsMelee = true;
            c.PlayerApproaching = approaching;
            c.HasValidCover = cover;
            return c;
        }

        [Test] public void Shoot_FullHp_07() => Assert.AreEqual(0.7f, Score(Seeing(10f)).Get(ActionId.Shoot), 1e-4f);
        [Test] public void Shoot_HalfHp_0525() => Assert.AreEqual(0.525f, Score(Seeing(10f, 0.5f)).Get(ActionId.Shoot), 1e-4f);
        [Test] public void Shoot_OutOfRange_0() => Assert.AreEqual(0f, Score(Seeing(13f)).Get(ActionId.Shoot));

        [Test] public void Cover_MeleeApproaching_085() =>
            Assert.AreEqual(0.85f, Score(MeleeApproaching(6f)).Get(ActionId.TakeCover), 1e-4f);

        [Test] public void Cover_MeleeNotApproaching_FullHp_0() =>
            Assert.AreEqual(0f, Score(MeleeApproaching(6f, approaching: false)).Get(ActionId.TakeCover));

        [Test]
        public void Cover_LowHp03_07()
        {
            var c = Seeing(10f, 0.3f);
            c.HasValidCover = true;
            Assert.AreEqual(0.7f, Score(c).Get(ActionId.TakeCover), 1e-4f);
        }

        [Test]
        public void Cover_Fatigued_Halved()
        {
            var c = MeleeApproaching(6f);
            c.CoverFatigued = true;
            Assert.AreEqual(0.425f, Score(c).Get(ActionId.TakeCover), 1e-4f);
        }

        [Test] public void Cover_NoValidCover_0() =>
            Assert.AreEqual(0f, Score(MeleeApproaching(6f, cover: false, selfHp: 0.2f)).Get(ActionId.TakeCover));

        [Test] public void Flee_PlayerWithin4_095() => Assert.AreEqual(0.95f, Score(Seeing(3f)).Get(ActionId.Flee), 1e-4f);

        // Review finding I3: a cornered Shooter whose flee probes all failed must fall back (shoot), not freeze in FLEE.
        [Test]
        public void Flee_Blocked_FallsBackToShoot()
        {
            var c = Seeing(3f);
            c.FleeBlocked = true;
            var s = Score(c);
            Assert.AreEqual(0f, s.Get(ActionId.Flee));
            Assert.AreEqual(ActionId.Shoot, UtilitySelector.Pick(s, ActionId.Flee, 0.1f));
        }

        [Test]
        public void AwareViaSquad_NoLineOfSight_Searches()
        {
            var s = Score(new UtilityContext { IsAware = true, CanSeePlayer = false, HasMemory = true, DistanceToPlayer = 10f, AttackRange = 12f, SelfHpPercent = 1f });
            Assert.AreEqual(ActionId.Search, UtilitySelector.Pick(s, ActionId.Patrol, 0.1f));
        }
    }
}
