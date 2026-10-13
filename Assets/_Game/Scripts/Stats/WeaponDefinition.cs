using UnityEngine;

namespace Razef.Stats
{
    [CreateAssetMenu(menuName = "Razef/Weapon Definition", fileName = "Weapon_")]
    public class WeaponDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Color color = Color.white;
        public AttackType attackType;

        [Header("Stats (design doc §4)")]
        public float damage;
        [Tooltip("Seconds between attacks.")]
        public float attackCooldown;
        public float range;
        [Tooltip("Fraction added to base move speed, e.g. 0.15 = +15%.")]
        public float movePercent;
        [Tooltip("Defense points as a fraction, e.g. 0.10 = +10%.")]
        public float defense;
        public float aoeRadius;
        public float castDelay;
        public float knockback;

        [Header("Attack shape")]
        public float projectileSpeed;
        public float arcAngle;
        public float pierceWidth;
        public float spreadAngle;

        public bool isUnarmed;
        public BuffDefinition[] buffs = new BuffDefinition[0];
    }
}
