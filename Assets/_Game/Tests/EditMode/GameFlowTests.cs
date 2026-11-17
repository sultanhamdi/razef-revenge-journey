using System.Collections.Generic;
using NUnit.Framework;
using Razef.Core;

namespace Razef.Tests
{
    public class GameFlowTests
    {
        GameFlow flow;
        List<RunPhase> phases;

        [SetUp]
        public void SetUp()
        {
            flow = new GameFlow();
            phases = new List<RunPhase>();
            flow.PhaseChanged += (from, to) => phases.Add(to);
            flow.Reset();
        }

        /// <summary>The squad reports "all dead"; GameManager commits it at end of frame (LateUpdate).</summary>
        void AllDeadThisFrame(bool playerDeadThisFrame = false)
        {
            flow.OnAllEnemiesDead();
            flow.CommitPendingClear(playerDeadThisFrame);
        }

        void ClearLevel()
        {
            AllDeadThisFrame();
            flow.OnAltarInteracted();
            flow.OnChoiceMade();
        }

        [Test]
        /// <summary>Levels 1–5 as in the GDD, each followed by a MathGate (the last one before the boss), then the Level 6
        /// boss; beating it wins (design doc §18).</summary>
        public void HappyPath_ReachesVictoryAfterBossLevel6()
        {
            Assert.AreEqual(RunPhase.SafeRoom, flow.Phase);
            Assert.IsTrue(flow.AltarAvailable);
            flow.OnAltarInteracted();
            Assert.AreEqual(RunPhase.Choosing, flow.Phase);
            flow.OnChoiceMade();
            Assert.AreEqual(RunPhase.SafeRoom, flow.Phase);
            Assert.IsTrue(flow.SafeRoomPicked);
            Assert.IsTrue(flow.OnDoorPassed());

            for (int level = 1; level < GameFlow.FinalLevel; level++)
            {
                Assert.AreEqual(RunPhase.Combat, flow.Phase, $"level {level}");
                Assert.AreEqual(level, flow.LevelIndex);
                Assert.IsFalse(flow.DoorShouldBeOpen);
                AllDeadThisFrame();
                Assert.AreEqual(RunPhase.Cleared, flow.Phase);
                Assert.IsTrue(flow.AltarAvailable);
                Assert.IsTrue(flow.DoorShouldBeOpen);
                flow.OnAltarInteracted();
                Assert.AreEqual(RunPhase.Choosing, flow.Phase);
                flow.OnChoiceMade();
                Assert.AreEqual(RunPhase.Cleared, flow.Phase);
                Assert.IsTrue(flow.DoorShouldBeOpen);
                Assert.IsTrue(flow.OnDoorPassed());
            }

            Assert.AreEqual(6, flow.LevelIndex);
            AllDeadThisFrame();
            Assert.AreEqual(RunPhase.Victory, flow.Phase);
            Assert.IsTrue(flow.IsTerminal);
        }

        [Test]
        public void AllDead_IsPendingUntilCommitted()
        {
            flow.OnDoorPassed();
            flow.OnAllEnemiesDead();
            Assert.AreEqual(RunPhase.Combat, flow.Phase);
            Assert.IsTrue(flow.ClearPending);
            flow.CommitPendingClear(false);
            Assert.AreEqual(RunPhase.Cleared, flow.Phase);
            Assert.IsFalse(flow.ClearPending);
        }

        [Test]
        public void SafeRoom_SkipPick_GoesToLevel1()
        {
            Assert.IsTrue(flow.DoorShouldBeOpen);
            Assert.IsTrue(flow.OnDoorPassed());
            Assert.AreEqual(RunPhase.Combat, flow.Phase);
            Assert.AreEqual(1, flow.LevelIndex);
        }

        [Test]
        public void Door_InCombat_Ignored()
        {
            flow.OnDoorPassed();
            Assert.IsFalse(flow.OnDoorPassed());
            Assert.AreEqual(RunPhase.Combat, flow.Phase);
            Assert.AreEqual(1, flow.LevelIndex);
        }

        [Test]
        public void Door_ClearedBeforeChoice_Allowed()
        {
            flow.OnDoorPassed();
            AllDeadThisFrame();
            Assert.IsTrue(flow.DoorShouldBeOpen);
            Assert.IsTrue(flow.OnDoorPassed());
            Assert.AreEqual(RunPhase.Combat, flow.Phase);
            Assert.AreEqual(2, flow.LevelIndex);
        }

        [Test]
        public void Altar_InCombat_Ignored()
        {
            flow.OnDoorPassed();
            flow.OnAltarInteracted();
            Assert.AreEqual(RunPhase.Combat, flow.Phase);
        }

        [Test]
        public void Altar_AfterChoice_NotAvailable()
        {
            flow.OnDoorPassed();
            ClearLevel();
            Assert.IsFalse(flow.AltarAvailable);
            flow.OnAltarInteracted();
            Assert.AreEqual(RunPhase.Cleared, flow.Phase);
        }

        [Test]
        public void SafeRoom_AltarOnlyOnce()
        {
            flow.OnAltarInteracted();
            flow.OnChoiceMade();
            Assert.IsFalse(flow.AltarAvailable);
            flow.OnAltarInteracted();
            Assert.AreEqual(RunPhase.SafeRoom, flow.Phase);
        }

        // Review Focus 2: the player dying on the same frame the last enemy dies is a loss.
        [Test]
        public void Death_ThenAllDeadSameFrame_IsGameOver()
        {
            flow.OnDoorPassed();
            phases.Clear();
            flow.OnPlayerDied();
            AllDeadThisFrame(playerDeadThisFrame: true);
            Assert.AreEqual(RunPhase.GameOver, flow.Phase);
            CollectionAssert.AreEqual(new[] { RunPhase.GameOver }, phases);
        }

        // Review finding I2: the kill landing first in the frame must not heal (Cleared) or win before the death.
        [Test]
        public void AllDead_ThenDeathSameFrame_IsGameOver()
        {
            flow.OnDoorPassed();
            phases.Clear();
            flow.OnAllEnemiesDead();
            flow.OnPlayerDied();
            flow.CommitPendingClear(true);
            Assert.AreEqual(RunPhase.GameOver, flow.Phase);
            CollectionAssert.AreEqual(new[] { RunPhase.GameOver }, phases);
        }

        [Test]
        public void FinalLevel_AllDead_ThenDeathSameFrame_IsGameOverNotVictory()
        {
            flow.OnDoorPassed();
            for (int i = 1; i < GameFlow.FinalLevel; i++) { ClearLevel(); flow.OnDoorPassed(); }
            Assert.AreEqual(GameFlow.FinalLevel, flow.LevelIndex);
            phases.Clear();
            flow.OnAllEnemiesDead();
            flow.CommitPendingClear(playerDeadThisFrame: true);
            Assert.AreEqual(RunPhase.GameOver, flow.Phase);
            CollectionAssert.DoesNotContain(phases, RunPhase.Victory);
        }

        [Test]
        public void AllDead_ThenLaterDeath_IsGameOver()
        {
            flow.OnDoorPassed();
            ClearLevel();
            flow.OnDoorPassed();
            flow.OnDoorPassed(); // ignored, still Combat L2
            AllDeadThisFrame();
            Assert.AreEqual(RunPhase.Cleared, flow.Phase);
            flow.OnPlayerDied();
            Assert.AreEqual(RunPhase.GameOver, flow.Phase);
        }

        [Test]
        public void TerminalPhase_IgnoresEverything()
        {
            flow.OnPlayerDied();
            flow.OnDoorPassed();
            flow.OnAltarInteracted();
            flow.OnChoiceMade();
            AllDeadThisFrame();
            Assert.AreEqual(RunPhase.GameOver, flow.Phase);
        }

        [Test]
        public void Reset_ReturnsToSafeRoom()
        {
            flow.OnDoorPassed();
            flow.OnAllEnemiesDead();
            flow.OnPlayerDied();
            flow.Reset();
            Assert.AreEqual(RunPhase.SafeRoom, flow.Phase);
            Assert.AreEqual(0, flow.LevelIndex);
            Assert.IsFalse(flow.IsTerminal);
            Assert.IsFalse(flow.SafeRoomPicked);
            Assert.IsFalse(flow.ClearPending);
            Assert.IsTrue(flow.AltarAvailable);
        }
    }
}
