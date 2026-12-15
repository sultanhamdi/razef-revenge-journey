using NUnit.Framework;
using Razef.AI;

namespace Razef.Tests
{
    public class VanguardScorerTests
    {
        static readonly UtilityTuning T = new UtilityTuning();

        static PlayerSnapshot Player(float defense = 0f, float damage = 15f, bool melee = true, float cooldown = 0f) =>
            new PlayerSnapshot { Defense = defense, Damage = damage, IsMelee = melee, AttackCooldownRemaining = cooldown, HpPercent = 1f, Reach = 2.5f };

        static ActionScores Score(UtilityContext c)
        {
            var s = new ActionScores();
            new VanguardScorer().Score(c, T, s);
            return s;
        }

        [TestCase(0.10f, 15f, 0.5f)]
        [TestCase(-0.50f, 15f, 1.0f)]
        [TestCase(0f, 30f, 0.43333f)]
        [TestCase(0.10f, 60f, 0.2f)]
        public void Aggression(float defense, float damage, float expected) =>
            Assert.AreEqual(expected, VanguardScorer.Aggression(Player(defense, damage), T), 1e-4f);

        [Test]
        public void Aware_NotInRange_ChaseScalesWithAggression()
        {
            var s = Score(new UtilityContext { IsAware = true, CanSeePlayer = true, Player = Player(-0.5f, 15f) });
            Assert.AreEqual(0.8f, s.Get(ActionId.Chase), 1e-4f);
            Assert.AreEqual(0f, s.Get(ActionId.Attack));
        }

        [Test]
        public void InRange_WithToken_Attack09() =>
            Assert.AreEqual(0.9f, Score(new UtilityContext { IsAware = true, CanSeePlayer = true, InAttackRange = true, HasAttackToken = true, Player = Player() }).Get(ActionId.Attack), 1e-4f);

        [Test]
        public void InRange_NoToken_Attack0() =>
            Assert.AreEqual(0f, Score(new UtilityContext { IsAware = true, CanSeePlayer = true, InAttackRange = true, HasAttackToken = false, Player = Player() }).Get(ActionId.Attack));

        [Test]
        public void MemoryOnly_Search05_Chase0()
        {
            var s = Score(new UtilityContext { HasMemory = true, Player = Player() });
            Assert.AreEqual(0.5f, s.Get(ActionId.Search), 1e-4f);
            Assert.AreEqual(0f, s.Get(ActionId.Chase));
        }

        [Test]
        public void Idle_OnlyPatrol015()
        {
            var s = Score(new UtilityContext { Player = Player() });
            Assert.AreEqual(0.15f, s.Get(ActionId.Patrol), 1e-4f);
            Assert.AreEqual(0f, s.Get(ActionId.Chase));
            Assert.AreEqual(0f, s.Get(ActionId.Search));
            Assert.AreEqual(0f, s.Get(ActionId.Attack));
        }

        [Test]
        public void ShouldHold_MeleeLowAggression_True() =>
            Assert.IsTrue(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(0f, 30f, melee: true) }, T));

        [Test]
        public void ShouldHold_RangedPlayer_False() =>
            Assert.IsFalse(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(0f, 30f, melee: false) }, T));

        [Test]
        public void ShouldHold_PlayerOnCooldown_False() =>
            Assert.IsFalse(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(0f, 30f, melee: true, cooldown: 0.8f) }, T));

        [Test]
        public void ShouldHold_LowDefensePlayer_False() =>
            Assert.IsFalse(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(-0.5f, 30f, melee: true) }, T));

        // GDD §5.2 example: Berserker Smash makes the Vanguard ignore its safe distance.
        [Test]
        public void ShouldHold_PlainHammer_True() =>
            Assert.IsTrue(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(0.20f, 30f, melee: true) }, T));

        [Test]
        public void ShouldHold_HammerWithBerserkerSmash_False() =>
            Assert.IsFalse(VanguardScorer.ShouldHold(new UtilityContext { Player = Player(-0.30f, 66f, melee: true) }, T));

        [Test]
        public void LowDefensePlayer_InRange_AttackBeatsChaseHysteresis()
        {
            var s = Score(new UtilityContext
            {
                IsAware = true,
                CanSeePlayer = true,
                InAttackRange = true,
                HasAttackToken = true,
                Player = Player(defense: -0.50f, damage: 15f),
            });
            Assert.AreEqual(ActionId.Attack, UtilitySelector.Pick(s, ActionId.Chase, T.hysteresis),
                "Attack must beat Chase + hysteresis even at maximum Aggression (1.0)");
        }

        [Test]
        public void BaitPatienceExpired_BreaksHoldAndAllowsAttack()
        {
            var c = new UtilityContext
            {
                Tactic = SquadTactic.BaitPunish,
                Role = SquadRole.Anchor,
                BaitPatienceExpired = true,
                Player = Player(damage: 30f, melee: true),
            };
            Assert.IsFalse(VanguardScorer.ShouldHold(c, T));
            Assert.IsTrue(VanguardScorer.OpeningAllowsAttack(c));
        }
    }
}
