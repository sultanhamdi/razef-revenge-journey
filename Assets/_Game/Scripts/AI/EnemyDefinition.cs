using System;
using UnityEngine;

namespace Razef.AI
{
    public enum EnemyArchetype
    {
        Vanguard,
        Shooter,
        Flanker,
        Dragon,
    }

    /// <summary>Utility AI constants (design doc §7.2–§7.3); tunable per enemy in the Inspector.</summary>
    [Serializable]
    public class UtilityTuning
    {
        [Header("General")]
        public float hysteresis = 0.1f;
        public float memoryDuration = 8f;
        public float squadShareWindow = 0.5f;
        public float patrolScore = 0.15f;
        public float searchScore = 0.5f;
        [Tooltip("Going to the squad tactician's slot (Reserve/Support/Regroup), design doc §7.6.")]
        public float repositionScore = 0.6f;

        [Header("Vanguard")]
        public float chaseBase = 0.4f;
        public float chaseAggressionWeight = 0.4f;
        public float attackScore = 0.9f;
        [Tooltip("Below this aggression the Vanguard keeps a safe distance from a melee player. 0.5 = hold only " +
                 "against hard-hitting melee builds (plain hammer, heavy blade); Berserker Smash (low defense) breaks it.")]
        public float holdAggressionThreshold = 0.5f;
        public float holdExtraDistance = 0.5f;
        public float lowDefPivot = 0.1f;
        public float lowDefRange = 0.6f;
        public float lowDefMaxBonus = 0.5f;
        public float highDmgPivot = 15f;
        public float highDmgRange = 30f;
        public float highDmgMaxPenalty = 0.3f;

        [Header("Shooter")]
        public float shootScore = 0.7f;
        public float coverMeleeScore = 0.85f;
        public float coverMeleeDistance = 8f;
        public float coverLowHpThreshold = 0.5f;
        public float coverSafeDuration = 2.5f;
        public float peekDuration = 2.0f;
        public float coverFatigueMultiplier = 0.5f;
        public float fleeScore = 0.95f;
        public float fleeDistance = 4f;
        [Tooltip("Telegraph before each shot: the Shooter glows, then fires at the predicted position.")]
        public float shotWindup = 0.3f;
        [Tooltip("Suppress & Advance burst (design doc §7.6): projectiles per shot, fan angle, damage per projectile.")]
        public int suppressCount = 3;
        public float suppressSpreadDeg = 12f;
        public float suppressDamageScale = 0.6f;

        [Header("Flanker")]
        public float flankScore = 0.6f;
        public float backstabScore = 0.95f;
        public float backstabMinAngle = 90f;
        public float flankRadius = 3.5f;
        public float flankAngle = 135f;
        public float backstabMultiplier = 1.5f;
        [Tooltip("Seconds of circling without getting behind before the Flanker strikes from the side (×1 damage).")]
        public float flankPatience = 3f;
        [Tooltip("Seconds the Flanker backs off after a strike (hit-and-run).")]
        public float retreatSeconds = 1.2f;

        [Header("Vanguard ring (design doc §7.5)")]
        [Tooltip("Seconds between steps around the ring while waiting for an attack token.")]
        public float strafeInterval = 1.2f;
        public float strafeStepDeg = 30f;

        [Header("Dragon (design doc §18, [Asumsi])")]
        public float dragonChaseScore = 0.4f;
        public float clawScore = 0.8f;
        [Tooltip("Added as the player's HP falls: the claw presses a weakened player.")] public float clawLowHpBonus = 0.15f;
        public float breathScore = 0.7f;
        [Tooltip("Added against a ranged build: the breath answers kiting.")] public float breathRangedBonus = 0.2f;
        [Tooltip("Added when the player stands beyond claw range.")] public float breathDistanceBonus = 0.1f;
        public float gustScore = 0.55f;
        [Tooltip("Added for a melee build that hits hard: the gust pushes it away.")] public float gustMeleeBonus = 0.35f;
        public float gustDamageFloor = 15f;
        public float gustDamagePivot = 35f;
    }

    [CreateAssetMenu(menuName = "Razef/Enemy Definition", fileName = "Enemy_")]
    public class EnemyDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public EnemyArchetype archetype;
        public bool isElite;

        [Header("Stats (design doc §7.1)")]
        public float maxHP;
        public float damage;
        public float moveSpeed;
        public float attackRange;
        public float fovAngle;
        public float viewDistance;
        public float attackCooldown;
        public float windup;
        public float projectileSpeed;

        [Tooltip("How far the player's weapons push this enemy (1 = full).")]
        public float knockbackScale = 1f;

        [Header("Greybox look")]
        public float scale = 1f;
        public Color color = Color.red;

        public UtilityTuning tuning = new UtilityTuning();
        [Tooltip("Only for the Dragon archetype.")] public BossTuning boss = new BossTuning();
        public GameObject prefab;

        public bool IsRanged => archetype == EnemyArchetype.Shooter;
    }
}
