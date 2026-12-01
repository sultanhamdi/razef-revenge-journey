using System;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Dynamic Difficulty Adjustment constants (design doc §7.5, [Asumsi]). Level 0 = the GDD numbers unchanged.</summary>
    [Serializable]
    public class DifficultyTuning
    {
        public bool enabled = true;
        [Tooltip("Share of max HP the player is expected to lose in one combat room.")]
        public float targetHpLoss = 0.35f;
        [Tooltip("How strongly the HP-loss error moves the level.")]
        public float gain = 1.2f;
        [Tooltip("A room cleared this fast (or slower) nudges the level by up to timeWeight.")]
        public float targetClearSeconds = 60f;
        public float timeWeight = 0.15f;
        [Tooltip("The level never moves more than this per room.")]
        public float maxStep = 0.35f;

        [Header("Effect at level ±1")]
        [Tooltip("Kept small on purpose: DDA mainly changes how smart the squad plays (Skill), not how hard it hits.")]
        public float damageSpread = 0.05f;
        public float cooldownSpread = 0.1f;
        public float windupSpread = 0.2f;
        public float aimLeadEasy = 0.3f;
        public float aimLeadHard = 0.9f;
        public float tokenGapEasy = 1.0f;
        public float tokenGapHard = 0.35f;
    }

    /// <summary>What one difficulty level does to the enemies spawned at it.</summary>
    public struct DifficultyModifiers
    {
        public float Level;
        public float DamageScale;
        public float CooldownScale;
        public float WindupScale;
        /// <summary>0 = Shooters aim at the player, 1 = full predicted lead.</summary>
        public float AimLead;
        /// <summary>Seconds the squad waits after a melee attack before another melee attacker may start.</summary>
        public float TokenGap;
        /// <summary>0..1 squad skill (design doc §7.6): how often the tactician picks coordinated tactics over Press,
        /// how fast members join the fight, how often Flankers feint.</summary>
        public float Skill;

        public static DifficultyModifiers Neutral => From(0f, new DifficultyTuning());

        public static DifficultyModifiers From(float level, DifficultyTuning t)
        {
            level = Mathf.Clamp(level, -1f, 1f);
            float k = (level + 1f) * 0.5f;
            return new DifficultyModifiers
            {
                Level = level,
                DamageScale = 1f + level * t.damageSpread,
                CooldownScale = 1f - level * t.cooldownSpread,
                WindupScale = 1f - level * t.windupSpread,
                AimLead = Mathf.Lerp(t.aimLeadEasy, t.aimLeadHard, k),
                TokenGap = Mathf.Lerp(t.tokenGapEasy, t.tokenGapHard, k),
                Skill = k,
            };
        }
    }

    /// <summary>Measures how a combat room went (HP lost, clear time) and moves a level in [-1, 1] after each clear.
    /// The new level applies to the next room's enemies, so nothing changes mid-fight.</summary>
    public sealed class DifficultyDirector
    {
        readonly DifficultyTuning tuning;
        float damageTaken;
        float startTime;
        bool inRoom;

        public DifficultyDirector(DifficultyTuning tuning) { this.tuning = tuning ?? new DifficultyTuning(); }

        public float Level { get; private set; }
        /// <summary>Change applied by the last cleared room (for the debug view).</summary>
        public float LastDelta { get; private set; }
        public float LastHpLoss { get; private set; }

        public DifficultyModifiers Modifiers => DifficultyModifiers.From(tuning.enabled ? Level : 0f, tuning);

        public void Reset()
        {
            Level = LastDelta = LastHpLoss = 0f;
            inRoom = false;
        }

        public void BeginRoom(float now)
        {
            damageTaken = 0f;
            startTime = now;
            inRoom = true;
        }

        public void RecordDamage(float amount)
        {
            if (inRoom && amount > 0f) damageTaken += amount;
        }

        public void EndRoom(float now, float playerMaxHp)
        {
            if (!inRoom) return;
            inRoom = false;
            LastHpLoss = playerMaxHp > 0f ? damageTaken / playerMaxHp : 0f;
            LastDelta = Step(LastHpLoss, now - startTime, tuning);
            if (tuning.enabled) Level = Mathf.Clamp(Level + LastDelta, -1f, 1f);
        }

        /// <summary>Positive when the player did better than expected (little HP lost, fast clear).</summary>
        public static float Step(float hpLoss, float seconds, DifficultyTuning t)
        {
            float hp = t.gain * (t.targetHpLoss - hpLoss);
            float time = t.targetClearSeconds > 0f
                ? Mathf.Clamp((t.targetClearSeconds - seconds) / t.targetClearSeconds, -1f, 1f) * t.timeWeight
                : 0f;
            return Mathf.Clamp(hp + time, -t.maxStep, t.maxStep);
        }
    }

    public static class AimMath
    {
        /// <summary>Where to shoot so a projectile at <paramref name="speed"/> meets a target moving at
        /// <paramref name="velocity"/>, scaled by <paramref name="lead"/> (0 = current position). Flat on XZ.</summary>
        public static Vector3 Lead(Vector3 shooter, Vector3 target, Vector3 velocity, float speed, float lead)
        {
            velocity.y = 0f;
            if (speed <= 0f || lead <= 0f) return target;
            Vector3 d = target - shooter;
            d.y = 0f;
            float t = d.magnitude / speed;
            return target + velocity * (t * lead);
        }
    }
}
