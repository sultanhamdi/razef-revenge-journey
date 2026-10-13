using System;
using UnityEngine;

namespace Razef.AI
{
    public enum EnemyArchetype
    {
        Vanguard,
        Shooter,
        Flanker,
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

        [Header("Flanker")]
        public float flankScore = 0.6f;
        public float backstabScore = 0.95f;
        public float backstabMinAngle = 90f;
        public float flankRadius = 3.5f;
        public float flankAngle = 135f;
        public float backstabMultiplier = 1.5f;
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

        [Header("Greybox look")]
        public float scale = 1f;
        public Color color = Color.red;

        public UtilityTuning tuning = new UtilityTuning();
        public GameObject prefab;

        public bool IsRanged => archetype == EnemyArchetype.Shooter;
    }
}
