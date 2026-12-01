using NUnit.Framework;
using Razef.AI;
using UnityEngine;

namespace Razef.Tests
{
    public class DifficultyTests
    {
        static readonly DifficultyTuning T = new DifficultyTuning();

        [Test]
        public void Neutral_IsGddNumbers()
        {
            var m = DifficultyModifiers.Neutral;
            Assert.AreEqual(0f, m.Level);
            Assert.AreEqual(1f, m.DamageScale, 1e-5f);
            Assert.AreEqual(1f, m.CooldownScale, 1e-5f);
            Assert.AreEqual(1f, m.WindupScale, 1e-5f);
        }

        [Test]
        public void Hard_HitsHarderFasterAndLeadsMore()
        {
            var hard = DifficultyModifiers.From(1f, T);
            var easy = DifficultyModifiers.From(-1f, T);
            Assert.Greater(hard.DamageScale, easy.DamageScale);
            Assert.Less(hard.CooldownScale, easy.CooldownScale);
            Assert.Less(hard.WindupScale, easy.WindupScale);
            Assert.Greater(hard.AimLead, easy.AimLead);
            Assert.Less(hard.TokenGap, easy.TokenGap);
        }

        [Test]
        public void FlawlessFastClear_RaisesLevel_ByAtMostMaxStep()
        {
            var d = new DifficultyDirector(T);
            d.BeginRoom(0f);
            d.EndRoom(20f, 100f);
            Assert.AreEqual(T.maxStep, d.Level, 1e-5f);
        }

        [Test]
        public void HeavyDamage_LowersLevel()
        {
            var d = new DifficultyDirector(T);
            d.BeginRoom(0f);
            d.RecordDamage(80f);
            d.EndRoom(60f, 100f);
            Assert.Less(d.Level, 0f);
            Assert.AreEqual(0.8f, d.LastHpLoss, 1e-5f);
        }

        [Test]
        public void OnTarget_StaysNeutral()
        {
            var d = new DifficultyDirector(T);
            d.BeginRoom(0f);
            d.RecordDamage(T.targetHpLoss * 100f);
            d.EndRoom(T.targetClearSeconds, 100f);
            Assert.AreEqual(0f, d.Level, 1e-4f);
        }

        [Test]
        public void Level_ClampedToOne_AndResetClears()
        {
            var d = new DifficultyDirector(T);
            for (int i = 0; i < 10; i++)
            {
                d.BeginRoom(0f);
                d.EndRoom(1f, 100f);
            }
            Assert.AreEqual(1f, d.Level, 1e-5f);
            d.Reset();
            Assert.AreEqual(0f, d.Level);
        }

        [Test]
        public void Disabled_KeepsNeutralModifiers()
        {
            var d = new DifficultyDirector(new DifficultyTuning { enabled = false });
            d.BeginRoom(0f);
            d.EndRoom(1f, 100f);
            Assert.AreEqual(1f, d.Modifiers.DamageScale, 1e-5f);
        }

        [Test]
        public void DamageOutsideRoom_Ignored()
        {
            var d = new DifficultyDirector(T);
            d.RecordDamage(50f);
            d.BeginRoom(0f);
            d.EndRoom(T.targetClearSeconds, 100f);
            Assert.Greater(d.Level, 0f);
        }

        [Test]
        public void AimLead_PredictsMovingTarget()
        {
            Vector3 aim = AimMath.Lead(Vector3.zero, new Vector3(0, 0, 12), new Vector3(5, 0, 0), 12f, 1f);
            Assert.AreEqual(5f, aim.x, 1e-4f, "12 units at 12 u/s = 1 s of travel");
            Assert.AreEqual(new Vector3(0, 0, 12), AimMath.Lead(Vector3.zero, new Vector3(0, 0, 12), new Vector3(5, 0, 0), 12f, 0f));
        }

        [Test]
        public void TokenGap_MakesSquadStrikeInTurns()
        {
            object a = new object(), b = new object();
            var pool = new AttackTokenPool(2) { Gap = 0.5f };
            Assert.IsTrue(pool.Request(a, 0f));
            pool.Release(a, 1f);
            Assert.IsFalse(pool.CanAcquire(b, 1.2f), "pool closed right after an attack");
            Assert.IsTrue(pool.CanAcquire(b, 1.5f));
        }

        [Test]
        public void Flanker_PatienceExpired_StrikesFromSide()
        {
            var t = new UtilityTuning();
            var scores = new ActionScores();
            new FlankerScorer().Score(new UtilityContext
            {
                IsAware = true, InAttackRange = true, AttackReady = true, HasAttackToken = true, FlankPatienceExpired = true,
            }, t, scores);
            Assert.AreEqual(t.backstabScore, scores.Get(ActionId.Backstab), 1e-5f);

            scores.Clear();
            new FlankerScorer().Score(new UtilityContext
            {
                IsAware = true, InAttackRange = true, AttackReady = true, HasAttackToken = true, IsBehindPlayer = true, Retreating = true,
            }, t, scores);
            Assert.AreEqual(0f, scores.Get(ActionId.Backstab), "no strike while retreating");
        }
    }
}
