using System;
using System.Collections.Generic;
using UnityEngine;

namespace Razef.AI
{
    public enum BossMove
    {
        Claw,
        FireBreath,
        WingGust,
    }

    /// <summary>One boss attack that hits an area in front of it (a cone) or all around it (angle 360).</summary>
    [Serializable]
    public class AreaStrike
    {
        public float damage;
        [Tooltip("Cone length, or circle radius when angle is 360.")] public float range;
        [Tooltip("Cone width in degrees; 360 = full circle.")] public float angle = 90f;
        public float windup;
        public float cooldown;
        public float knockback;
        [Tooltip("Which attack state of the model's Animator plays (CharacterAnimator.PlayAttack index).")]
        public int animIndex;
        [Tooltip("Spawned at the boss, facing the strike, when it lands.")] public GameObject vfx;

        /// <summary>Flat test: within <paramref name="range"/> and inside the cone (a 360° strike hits all around).</summary>
        public static bool Hits(Vector3 origin, Vector3 forward, Vector3 target, float range, float angle)
        {
            Vector3 to = target - origin;
            to.y = 0f;
            forward.y = 0f;
            if (to.magnitude > range) return false;
            if (angle >= 360f || to.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(forward, to) <= angle * 0.5f;
        }
    }

    /// <summary>Boss attacks and phase 2 (design doc §18). Numbers are [Asumsi]: the GDD has no boss.</summary>
    [Serializable]
    public class BossTuning
    {
        public AreaStrike claw = new AreaStrike();
        public AreaStrike breath = new AreaStrike();
        public AreaStrike gust = new AreaStrike();

        [Header("Phase 2")]
        [Range(0f, 1f)] public float phase2Threshold = 0.5f;
        public float phase2CooldownScale = 0.7f;
        public float phase2WindupScale = 0.8f;
        public float roarSeconds = 1.6f;
        [Tooltip("Animator attack index of the phase-2 roar.")] public int roarAnimIndex = 3;

        [Header("Phase 2 fire pools (left behind by the breath)")]
        public GameObject firePoolPrefab;
        public int firePools = 3;
        public float firePoolRadius = 1.2f;
        public float firePoolDps = 8f;
        public float firePoolSeconds = 4f;

        public AreaStrike For(BossMove move) => move switch
        {
            BossMove.Claw => claw,
            BossMove.FireBreath => breath,
            _ => gust,
        };
    }

    /// <summary>Each boss move has its own cooldown.</summary>
    public sealed class BossCooldowns
    {
        readonly Dictionary<BossMove, float> readyAt = new Dictionary<BossMove, float>();

        public bool Ready(BossMove move, float now) => !readyAt.TryGetValue(move, out var t) || now >= t;

        public void Use(BossMove move, float now, float cooldown) => readyAt[move] = now + cooldown;
    }

    /// <summary>Phase 2 starts the first time HP drops below the threshold.</summary>
    public sealed class BossPhase
    {
        readonly float threshold;

        public BossPhase(float threshold) => this.threshold = threshold;

        public bool Enraged { get; private set; }

        /// <summary>True only on the update that crosses the threshold (time to roar).</summary>
        public bool Update(float hpPercent)
        {
            if (Enraged || hpPercent >= threshold) return false;
            Enraged = true;
            return true;
        }
    }
}
