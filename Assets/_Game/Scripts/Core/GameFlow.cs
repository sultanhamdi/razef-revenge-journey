using System;

namespace Razef.Core
{
    public enum RunPhase
    {
        SafeRoom,
        Combat,
        Cleared,
        Choosing,
        Victory,
        GameOver,
    }

    /// <summary>The run's state machine (design doc §2): Safe Room → Combat → Cleared → Choosing (MathGate) → … → Victory,
    /// GameOver from anywhere. Plain C# so every transition is unit-tested; once terminal it ignores all events.</summary>
    public sealed class GameFlow
    {
        /// <summary>Levels 1–5 follow the GDD; Level 6 is the dragon boss added by the team (design doc §18).</summary>
        public const int FinalLevel = 6;

        public RunPhase Phase { get; private set; }
        public int LevelIndex { get; private set; }
        public bool ChoiceMade { get; private set; }
        public bool SafeRoomPicked { get; private set; }

        public bool IsTerminal => Phase == RunPhase.Victory || Phase == RunPhase.GameOver;
        public bool DoorShouldBeOpen => Phase == RunPhase.SafeRoom || Phase == RunPhase.Cleared || Phase == RunPhase.Choosing;
        public bool AltarAvailable => (Phase == RunPhase.SafeRoom && !SafeRoomPicked) || (Phase == RunPhase.Cleared && !ChoiceMade);

        /// <summary>(from, to)</summary>
        public event Action<RunPhase, RunPhase> PhaseChanged;

        public void Reset()
        {
            LevelIndex = 0;
            ChoiceMade = false;
            SafeRoomPicked = false;
            ClearPending = false;
            SetPhase(RunPhase.SafeRoom, force: true);
        }

        /// <summary>Returns true when the next level must be loaded.</summary>
        public bool OnDoorPassed()
        {
            if (IsTerminal || !DoorShouldBeOpen) return false;
            LevelIndex++;
            ChoiceMade = false;
            SetPhase(RunPhase.Combat);
            return true;
        }

        /// <summary>True between the squad reporting "all dead" and <see cref="CommitPendingClear"/> at end of frame.</summary>
        public bool ClearPending { get; private set; }

        /// <summary>Marks the level as cleared but doesn't resolve it yet: a hit later in the same frame may still kill
        /// the player, and dying must win over clearing (review finding I2). Call <see cref="CommitPendingClear"/> once
        /// per frame after all Updates (GameManager.LateUpdate).</summary>
        public void OnAllEnemiesDead()
        {
            if (Phase != RunPhase.Combat) return;
            ClearPending = true;
        }

        public void CommitPendingClear(bool playerDeadThisFrame)
        {
            if (!ClearPending) return;
            ClearPending = false;
            if (IsTerminal || Phase != RunPhase.Combat) return;
            if (playerDeadThisFrame)
            {
                SetPhase(RunPhase.GameOver);
                return;
            }
            if (LevelIndex >= FinalLevel)
            {
                SetPhase(RunPhase.Victory);
                return;
            }
            ChoiceMade = false;
            SetPhase(RunPhase.Cleared);
        }

        public void OnAltarInteracted()
        {
            if (IsTerminal || !AltarAvailable) return;
            SetPhase(RunPhase.Choosing);
        }

        public void OnChoiceMade()
        {
            if (Phase != RunPhase.Choosing) return;
            if (LevelIndex == 0)
            {
                SafeRoomPicked = true;
                SetPhase(RunPhase.SafeRoom);
            }
            else
            {
                ChoiceMade = true;
                SetPhase(RunPhase.Cleared);
            }
        }

        public void OnPlayerDied()
        {
            if (IsTerminal) return;
            SetPhase(RunPhase.GameOver);
        }

        /// <summary>Debug-only (F1) jump directly to any level: 0 = Safe Room, 1..FinalLevel = Combat/Boss.</summary>
        public void DebugJumpToLevel(int targetLevel)
        {
            targetLevel = Math.Clamp(targetLevel, 0, FinalLevel);
            LevelIndex = targetLevel;
            ChoiceMade = false;
            ClearPending = false;
            SetPhase(targetLevel == 0 ? RunPhase.SafeRoom : RunPhase.Combat, force: true);
        }

        void SetPhase(RunPhase next, bool force = false)
        {
            var from = Phase;
            if (!force && from == next) return;
            Phase = next;
            PhaseChanged?.Invoke(from, next);
        }
    }
}
