using Razef.Combat;
using Razef.Player;
using Razef.Stats;
using UnityEngine;
using UnityEngine.AI;

namespace Razef.Characters
{
    /// <summary>Drives a character model's Animator from gameplay (design doc §17): locomotion speed from the
    /// CharacterController or NavMeshAgent, attack/hit triggers and death. The Animator sits on the model child so the
    /// model can stay behind as a corpse when the enemy itself is destroyed.</summary>
    public class CharacterAnimator : MonoBehaviour
    {
        public static readonly int SpeedId = Animator.StringToHash("Speed");
        /// <summary>The player's local velocity for its 2D locomotion (it faces the camera, so it also strafes).</summary>
        public static readonly int MoveXId = Animator.StringToHash("MoveX");
        public static readonly int MoveZId = Animator.StringToHash("MoveZ");
        public static readonly int AttackId = Animator.StringToHash("Attack");
        public static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
        public static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        public static readonly int HitId = Animator.StringToHash("Hit");
        public static readonly int DeadId = Animator.StringToHash("Dead");

        /// <summary>Player attack index 1: shots and spells; 0: everything swung or thrust.</summary>
        public const int MeleeAttack = 0, RangedAttack = 1;

        public Animator animator;
        [Tooltip("Length of each attack clip in seconds (index = AttackIndex), to fit an attack to its timing.")]
        public float[] attackClipLengths = { 1f };
        [Tooltip("How long a dead enemy's model lingers (unscaled seconds).")]
        public float corpseSeconds = 1.8f;

        Health health;
        NavMeshAgent agent;
        PlayerController player;
        PlayerCombat combat;

        void Awake()
        {
            health = GetComponent<Health>();
            agent = GetComponent<NavMeshAgent>();
            player = GetComponent<PlayerController>();
            combat = GetComponent<PlayerCombat>();
            if (health != null)
            {
                health.Damaged += OnDamaged;
                health.Died += OnDied;
            }
            if (combat != null) combat.AttackStarted += OnPlayerAttack;
        }

        void OnDestroy()
        {
            if (health != null)
            {
                health.Damaged -= OnDamaged;
                health.Died -= OnDied;
            }
            if (combat != null) combat.AttackStarted -= OnPlayerAttack;
        }

        void Update()
        {
            if (animator == null || (health != null && health.IsDead)) return;
            Vector3 v = player != null ? player.Velocity : agent != null && agent.enabled ? agent.velocity : Vector3.zero;
            v.y = 0f;
            animator.SetFloat(SpeedId, v.magnitude, 0.08f, Time.deltaTime);
            if (player != null)
            {
                Vector3 local = transform.InverseTransformDirection(v);
                animator.SetFloat(MoveXId, local.x, 0.08f, Time.deltaTime);
                animator.SetFloat(MoveZId, local.z, 0.08f, Time.deltaTime);
            }
        }

        /// <summary>Plays attack <paramref name="index"/> sped up or slowed down to last <paramref name="duration"/>.</summary>
        public void PlayAttack(int index, float duration)
        {
            if (animator == null || attackClipLengths.Length == 0) return;
            index = Mathf.Clamp(index, 0, attackClipLengths.Length - 1);
            animator.SetInteger(AttackIndexId, index);
            animator.SetFloat(AttackSpeedId, SpeedToFit(attackClipLengths[index], duration));
            animator.SetTrigger(AttackId);
        }

        public static float SpeedToFit(float clipLength, float duration) =>
            Mathf.Clamp(clipLength / Mathf.Max(duration, 0.05f), 0.5f, 3f);

        /// <summary>Detaches the model so it can finish dying after this GameObject is destroyed; it removes itself
        /// after <see cref="corpseSeconds"/> of unscaled time, so a pause or the end screen doesn't freeze it.</summary>
        public GameObject LeaveCorpse()
        {
            if (animator == null) return null;
            var model = animator.gameObject;
            model.transform.SetParent(null, true);
            model.AddComponent<Corpse>().seconds = corpseSeconds;
            Die();
            return model;
        }

        void OnPlayerAttack(AttackType type, float cooldown)
        {
            int index = type == AttackType.Projectile || type == AttackType.MagicProjectile ? RangedAttack : MeleeAttack;
            PlayAttack(index, Mathf.Clamp(cooldown * 0.9f, 0.25f, 1.2f));
        }

        void OnDamaged(DamageInfo _, float dealt)
        {
            if (animator != null && dealt > 0f && health != null && !health.IsDead) animator.SetTrigger(HitId);
        }

        void OnDied(Health _) => Die();

        void Die()
        {
            if (animator == null) return;
            animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            animator.SetBool(DeadId, true);
        }
    }
}
