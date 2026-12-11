using UnityEngine;

namespace Razef.Stats
{
    [CreateAssetMenu(menuName = "Razef/Weapon Definition", fileName = "Weapon_")]
    public class WeaponDefinition : ScriptableObject
    {
        public string id;
        public string displayName;
        public Sprite icon;
        public Color color = Color.white;
        public AttackType attackType;

        [Header("Stats (design doc §4)")]
        public float damage;
        [Tooltip("Seconds between attacks.")]
        public float attackCooldown;
        [Tooltip("Metres. Melee reach, or how far a shot flies. The bow and the staff use UnlimitedRange.")]
        public float range;

        /// <summary>"Unlimited" range for the bow and the staff (design doc §4): their shots fly until they hit an
        /// enemy or a wall. A finite cap only so a shot into the sky or through the floor still disappears.</summary>
        public const float UnlimitedRange = 200f;
        [Tooltip("Fraction added to base move speed, e.g. 0.15 = +15%.")]
        public float movePercent;
        [Tooltip("Defense points as a fraction, e.g. 0.10 = +10%.")]
        public float defense;
        public float aoeRadius;
        public float castDelay;
        public float knockback;
        [Tooltip("Seconds from the click to the impact frame (damage, VFX, sound). The staff uses its cast delay instead.")]
        public float windup;
        [Tooltip("Player attack clip: 0 = slash (Attack01), 1 = thrust (Attack02Start), 2 = ground slam (Attack04).")]
        public int attackAnimation;
        [Tooltip("Melee hit-stop (s): the player's and the hit enemies' animations pause this long when a swing lands. 0 = none.")]
        public float hitStop;
        [Tooltip("Camera shake (m) when a swing lands, over 0.15 s. 0 = none (only the hammer).")]
        public float hitShake;
        [Tooltip("Raised in the left hand (the bow, spec 2026-12-08 pose busur §2.2): it rests in the right hand, and while aiming or shooting ArmPose moves it to the left hand, upright, and draws the string with the right hand.")]
        public bool heldInLeftHand;

        [Header("Attack shape")]
        public float projectileSpeed;
        public float arcAngle;
        public float pierceWidth;
        public float spreadAngle;

        public bool isUnarmed;
        public BuffDefinition[] buffs = new BuffDefinition[0];

        [Header("Visuals")]
        public GameObject visualPrefab;
        public Vector3 holdOffset;
        public Vector3 holdRotation;
        public Vector3 holdScale = Vector3.one;

        [Tooltip("Optional off-hand model (e.g. for dual fists).")]
        public GameObject offHandVisualPrefab;
        public Vector3 offHandOffset;
        public Vector3 offHandRotation;
        public Vector3 offHandScale = Vector3.one;

        [Tooltip("Optional projectile override (e.g. arrow for bow).")]
        public Razef.Combat.Projectile projectilePrefab;

        [Header("Visual Effects")]
        [Tooltip("Visual effect spawned at the player or weapon when attacking.")]
        public GameObject attackVfxPrefab;
        [Tooltip("Visual effect spawned at targets hit by this weapon.")]
        public GameObject hitVfxPrefab;
    }
}
