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
        /// <summary>Playback rate of the player's locomotion: actual speed / <see cref="runSpeed"/>.</summary>
        public static readonly int MoveRateId = Animator.StringToHash("MoveRate");
        /// <summary>The player's jump and dodge (spec 2026-11-19 §3.5).</summary>
        public static readonly int GroundedId = Animator.StringToHash("Grounded");
        public static readonly int VerticalSpeedId = Animator.StringToHash("VerticalSpeed");
        public static readonly int DodgingId = Animator.StringToHash("Dodging");
        /// <summary>The jump pose shows after this long in the air (or at once when rising), so a step off a floor seam
        /// doesn't flash it.</summary>
        public const float AirborneDelay = 0.1f;
        /// <summary>Vertical speed (m/s) that maps to VerticalSpeed ±1 (fully rising / falling pose).</summary>
        public const float VerticalSpeedScale = 5f;
        public static readonly int AttackId = Animator.StringToHash("Attack");
        public static readonly int AttackIndexId = Animator.StringToHash("AttackIndex");
        public static readonly int AttackSpeedId = Animator.StringToHash("AttackSpeed");
        public static readonly int HitId = Animator.StringToHash("Hit");
        public static readonly int DeadId = Animator.StringToHash("Dead");
        /// <summary>Player only (spec 2026-12-11 §2): the guard is up, and a hit was caught on it.</summary>
        public static readonly int BlockingId = Animator.StringToHash("Blocking");
        public static readonly int BlockHitId = Animator.StringToHash("BlockHit");

        /// <summary>Player attack index 1: shots and spells; 0: everything swung or thrust.</summary>
        public const int MeleeAttack = 0, RangedAttack = 1;
        /// <summary>Above this speed (m/s) the player's blend is fully in a run; the feet's pace then follows MoveRate.</summary>
        public const float FullBlendSpeed = 1f;
        /// <summary>MoveRate limits: spear + Phalanx Stance runs at 0.57, bow + Agility Draw at 1.5; the dodge is capped.</summary>
        public const float MinMoveRate = 0.5f, MaxMoveRate = 1.6f;

        public Animator animator;
        [Tooltip("Speed (m/s) the run clips are timed to at MoveRate 1: the player's base Move Speed (set by the builder).")]
        public float runSpeed = 5f;
        [Tooltip("Length of each attack clip in seconds (index = AttackIndex), to fit an attack to its timing.")]
        public float[] attackClipLengths = { 1f };
        [Tooltip("Player only: normalized time each attack clip starts at (its Any State transition offset).")]
        public float[] attackStart = new float[0];
        [Tooltip("Player only: normalized time the hand or weapon reaches the target in each attack clip.")]
        public float[] attackImpact = new float[0];
        [Tooltip("How long a dead enemy's model lingers (unscaled seconds).")]
        public float corpseSeconds = 1.8f;

        /// <summary>The slam clip waits here (normalized) with the hammer at its highest while it charges, reached in
        /// <see cref="ChargeRaise"/> s (spec 2026-12-12 ciri khas §2).</summary>
        public const float ChargeHold = 0.25f, ChargeRaise = 0.25f;
        const string UpperBody = "UpperBody";

        Health health;
        NavMeshAgent agent;
        PlayerController player;
        CharacterController body;
        PlayerCombat combat;
        bool charging;
        float chargeTime;
        Vector3 prevFlatPos;
        bool hasPrevFlatPos;

        /// <summary>Caps an enemy's NavMeshAgent velocity by actual frame displacement so a blocked enemy never walks
        /// in place against a wall, pillar, or teammate.</summary>
        public static float EnemyLocomotionSpeed(float agentSpeed, float displacementSpeed) =>
            Mathf.Min(Mathf.Max(0f, agentSpeed), Mathf.Max(0f, displacementSpeed));

        void Awake()
        {
            health = GetComponent<Health>();
            agent = GetComponent<NavMeshAgent>();
            player = GetComponent<PlayerController>();
            body = GetComponent<CharacterController>();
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
            // The player's body velocity is what the CharacterController actually moved (a wall stops the legs too).
            Vector3 v = player != null ? (body != null ? body.velocity : player.Velocity)
                : agent != null && agent.enabled ? agent.velocity : Vector3.zero;
            v.y = 0f;
            float speed = v.magnitude;
            if (player == null)
            {
                Vector3 flatPos = new Vector3(transform.position.x, 0f, transform.position.z);
                if (hasPrevFlatPos && Time.deltaTime > 1e-5f)
                {
                    float dispSpeed = Vector3.Distance(flatPos, prevFlatPos) / Time.deltaTime;
                    speed = EnemyLocomotionSpeed(speed, dispSpeed);
                }
                prevFlatPos = flatPos;
                hasPrevFlatPos = true;
            }
            animator.SetFloat(SpeedId, speed, 0.08f, Time.deltaTime);
            if (player != null)
            {
                Vector2 blend = MoveBlend(transform.InverseTransformDirection(v));
                animator.SetFloat(MoveXId, blend.x, 0.08f, Time.deltaTime);
                animator.SetFloat(MoveZId, blend.y, 0.08f, Time.deltaTime);
                animator.SetFloat(MoveRateId, MoveRate(v.magnitude, runSpeed), 0.08f, Time.deltaTime);
                animator.SetBool(GroundedId, !ShowAirborne(player.IsGrounded, player.VerticalSpeed, player.AirTime, player.InDodgeHop));
                animator.SetFloat(VerticalSpeedId, Mathf.Clamp(player.VerticalSpeed / VerticalSpeedScale, -1f, 1f));
                animator.SetBool(DodgingId, player.IsDodging);
                if (combat != null && combat.Block != null) animator.SetBool(BlockingId, combat.Block.IsBlocking);
                UpdateCharge();
            }
        }

        int ChargeClip => Mathf.Clamp(combat.Build.Weapon.attackAnimation, 0, attackClipLengths.Length - 1);
        float ChargeStart(int clip) => clip < attackStart.Length ? attackStart[clip] : 0f;

        /// <summary>Raises the hammer and holds it there while Attack is held; a dropped charge lets the arms go.</summary>
        void UpdateCharge()
        {
            bool now = combat != null && combat.IsCharging;
            if (now)
            {
                int clip = ChargeClip;
                chargeTime += Time.deltaTime;
                // Starting, or a hit reaction took the arms: raise (again).
                if (!charging || (chargeTime > ChargeRaise && !InAttackState(clip)))
                {
                    chargeTime = 0f;
                    animator.SetInteger(AttackIndexId, clip);
                    animator.SetFloat(AttackSpeedId, (ChargeHold - ChargeStart(clip)) * attackClipLengths[clip] / ChargeRaise);
                    animator.SetTrigger(AttackId);
                }
                else if (chargeTime >= ChargeRaise) animator.SetFloat(AttackSpeedId, 0f);
            }
            else if (charging)
            {
                animator.ResetTrigger(AttackId);
                animator.CrossFadeInFixedTime(UpperBody + ".Empty", 0.12f, animator.GetLayerIndex(UpperBody));
            }
            charging = now;
        }

        bool InAttackState(int clip)
        {
            int layer = animator.GetLayerIndex(UpperBody);
            if (layer < 0) return true;
            string state = "Attack" + clip;
            return animator.GetCurrentAnimatorStateInfo(layer).IsName(state) ||
                (animator.IsInTransition(layer) && animator.GetNextAnimatorStateInfo(layer).IsName(state));
        }

        /// <summary>Whether the jump pose shows: off the ground and either rising or in the air longer than
        /// <see cref="AirborneDelay"/>; never for the ground dodge's small hop (<paramref name="dodgeHop"/>), which would
        /// otherwise blip Dodge → Airborne → Land when it lands a frame after the dash ends.</summary>
        public static bool ShowAirborne(bool grounded, float verticalSpeed, float airTime, bool dodgeHop) =>
            !grounded && !dodgeHop && (verticalSpeed > 0.1f || airTime > AirborneDelay);

        /// <summary>The player's blend point from its local velocity: the move direction, shortened toward idle below
        /// <see cref="FullBlendSpeed"/>.</summary>
        public static Vector2 MoveBlend(Vector3 localVelocity)
        {
            var flat = new Vector2(localVelocity.x, localVelocity.z);
            float speed = flat.magnitude;
            return speed < 1e-4f ? Vector2.zero : flat / speed * Mathf.Clamp01(speed / FullBlendSpeed);
        }

        /// <summary>Locomotion playback rate: the run clips' feet carry the body at <paramref name="clipSpeed"/> at rate 1,
        /// so rate = speed / clipSpeed (within <see cref="MinMoveRate"/>..<see cref="MaxMoveRate"/>). Standing still plays
        /// the idle at rate 1.</summary>
        public static float MoveRate(float speed, float clipSpeed)
        {
            if (clipSpeed <= 0f) return 1f;
            float rate = Mathf.Clamp(speed / clipSpeed, MinMoveRate, MaxMoveRate);
            return Mathf.Lerp(1f, rate, Mathf.Clamp01(speed / FullBlendSpeed));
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

        /// <summary>Plays attack <paramref name="index"/> so its impact frame lands <paramref name="timeToImpact"/>
        /// seconds from now (spec 2026-12-06 §3.2). Clips without an impact fraction fall back to <see cref="PlayAttack"/>.</summary>
        public void PlayAttackAt(int index, float timeToImpact)
        {
            if (animator == null || attackClipLengths.Length == 0) return;
            index = Mathf.Clamp(index, 0, attackClipLengths.Length - 1);
            if (index >= attackImpact.Length || index >= attackStart.Length)
            {
                PlayAttack(index, timeToImpact);
                return;
            }
            animator.SetInteger(AttackIndexId, index);
            animator.SetFloat(AttackSpeedId, SpeedToImpact(attackClipLengths[index], attackStart[index], attackImpact[index], timeToImpact));
            animator.SetTrigger(AttackId);
        }

        /// <summary>Playback speed that carries a clip from <paramref name="start"/> to <paramref name="impact"/>
        /// (normalized) in <paramref name="timeToImpact"/> seconds, clamped 0.5–3 like <see cref="SpeedToFit"/>.</summary>
        public static float SpeedToImpact(float clipLength, float start, float impact, float timeToImpact)
        {
            if (timeToImpact <= 0f) return 3f;
            return Mathf.Clamp((impact - start) * clipLength / timeToImpact, 0.5f, 3f);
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
            var build = combat != null ? combat.Build : null;
            var plan = combat != null ? combat.CurrentAttack : default;
            if (plan.Charged && charging)
            {
                charging = false;
                if (InAttackState(plan.Animation))
                {
                    // The hammer is already up: let the clip run on, so the head lands at the end of the windup.
                    float start = ChargeStart(plan.Animation);
                    float at = Mathf.Lerp(start, ChargeHold, chargeTime / ChargeRaise);
                    animator.SetFloat(AttackSpeedId, SpeedToImpact(attackClipLengths[plan.Animation], at, attackImpact[plan.Animation], plan.Windup));
                    return;
                }
            }
            if (build != null && build.Weapon != null && plan.Windup > 0f)
            {
                PlayAttackAt(plan.Animation, plan.Windup);
                return;
            }
            int index = type == AttackType.Projectile || type == AttackType.MagicProjectile ? RangedAttack : MeleeAttack;
            PlayAttack(index, Mathf.Clamp(cooldown * 0.9f, 0.25f, 1.2f));
        }

        void OnDamaged(DamageInfo info, float dealt)
        {
            if (animator == null || dealt <= 0f || health == null || health.IsDead) return;
            animator.SetTrigger(info.Blocked ? BlockHitId : HitId);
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
