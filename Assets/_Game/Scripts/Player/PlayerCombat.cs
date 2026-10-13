using System;
using System.Collections;
using Razef.AI;
using Razef.Combat;
using Razef.Progression;
using Razef.Stats;
using UnityEngine;

namespace Razef.Player
{
    /// <summary>Applies the current build's stats to the player and performs its attacks (design doc §3–§4).</summary>
    [RequireComponent(typeof(Health), typeof(PlayerController), typeof(PlayerInputReader))]
    public class PlayerCombat : MonoBehaviour
    {
        public Projectile projectilePrefab;
        public Material flashMaterial;

        Health health;
        PlayerController controller;
        PlayerInputReader input;
        bool casting;

        public PlayerBuild Build { get; private set; }
        public float AttackCooldownRemaining { get; private set; }
        public Health Health => health;
        public PlayerController Controller => controller;
        public PlayerInputReader Input => input;

        public event Action<float> DamageDealt;

        void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
        }

        public void Initialize(PlayerBuild build)
        {
            if (Build != null) Build.Changed -= ApplyStats;
            Build = build;
            Build.Changed += ApplyStats;
            health.Initialize(build.Stats.MaxHP);
            health.DefenseProvider = () => Build.Stats.Defense;
            ApplyStats();
        }

        void OnDestroy()
        {
            if (Build != null) Build.Changed -= ApplyStats;
        }

        void ApplyStats()
        {
            health.SetMax(Build.Stats.MaxHP);
            controller.MoveSpeed = Build.Stats.MoveSpeed;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            AttackCooldownRemaining = Mathf.Max(0f, AttackCooldownRemaining - dt);
            if (Build != null && input.AttackHeld && !controller.IsDodging)
                TryAttack(controller.AimPoint - transform.position);
        }

        public bool TryAttack(Vector3 direction)
        {
            if (Build == null || health.IsDead || casting || AttackCooldownRemaining > 0f) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f) direction = transform.forward;

            var stats = Build.Stats;
            AttackCooldownRemaining = stats.AttackCooldown;
            if (stats.AttackType == AttackType.MagicProjectile && stats.CastDelay > 0f)
                StartCoroutine(CastThenFire(direction, stats));
            else
                Fire(direction, stats);
            return true;
        }

        IEnumerator CastThenFire(Vector3 direction, ComputedStats stats)
        {
            casting = true;
            yield return new WaitForSeconds(stats.CastDelay);
            casting = false;
            if (!health.IsDead) Fire(direction, stats);
        }

        void Fire(Vector3 direction, ComputedStats stats)
        {
            WeaponAttackExecutor.Execute(new AttackRequest
            {
                Stats = stats,
                Origin = transform.position,
                Direction = direction,
                Instigator = gameObject,
                Team = Team.Player,
                ProjectilePrefab = projectilePrefab,
                OnDamageDealt = OnDamageDealt,
            });
            AttackFlash.Show(flashMaterial, transform.position, direction, stats, Build.Weapon.color);
        }

        void OnDamageDealt(float amount)
        {
            DamageDealt?.Invoke(amount);
            if (Build.Stats.Lifesteal > 0f) health.Heal(amount * Build.Stats.Lifesteal);
        }

        public PlayerSnapshot GetSnapshot()
        {
            var stats = Build?.Stats;
            return new PlayerSnapshot
            {
                Position = transform.position,
                Forward = transform.forward,
                Velocity = controller.Velocity,
                Defense = stats?.Defense ?? 0f,
                HpPercent = health.Percent,
                Damage = stats?.Damage ?? 0f,
                Reach = stats?.Reach ?? 0f,
                AttackCooldownRemaining = AttackCooldownRemaining,
                IsMelee = stats?.IsMelee ?? true,
            };
        }
    }
}
