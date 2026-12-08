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

        Health health;
        PlayerController controller;
        PlayerInputReader input;
        PlayerWeaponVisual visual;
        bool casting;
        int dodges;   // dodges started so far: a dodge during a windup cancels its hit
        PlayerController dodgeSource;
        Health deathSource;
        bool pendingCancelled; // the pending windup's AttackCancelled has been raised

        /// <summary>A delayed hit lands only if the player is alive, not dodging, and hasn't dodged since the click.</summary>
        public static bool HitLands(bool dead, bool dodging, int dodgesAtClick, int dodgesNow) =>
            !dead && !dodging && dodgesAtClick == dodgesNow;

        /// <summary>Seconds from the click to the hit: the staff's cast delay, otherwise the weapon's windup (spec 2026-12-06).</summary>
        public static float WindupFor(WeaponDefinition weapon, ComputedStats stats)
        {
            if (stats != null && stats.AttackType == AttackType.MagicProjectile) return Mathf.Max(0f, stats.CastDelay);
            return weapon != null ? Mathf.Max(0f, weapon.windup) : 0f;
        }

        public PlayerBuild Build { get; private set; }
        public float AttackCooldownRemaining { get; private set; }
        public Vector3 LastAttackDirection { get; private set; } = Vector3.forward;
        public Health Health => health;
        public PlayerController Controller => controller;
        public PlayerInputReader Input => input;
        /// <summary>Aim mode (hold right click with a ranged weapon): the camera zooms over the shoulder.</summary>
        public bool IsAiming => Build != null && input != null && health != null && CanAim(input.AimZoomHeld, Build.Stats.AttackType, health.IsDead);

        /// <summary>Only ranged weapons (Panah, Tongkat) aim, and never while dead.</summary>
        public static bool CanAim(bool aimHeld, AttackType type, bool dead) =>
            aimHeld && !dead && (type == AttackType.Projectile || type == AttackType.MagicProjectile);

        public event Action<float> DamageDealt;
        public event Action<WeaponDefinition> WeaponEquipped;
        public event Action<AttackType, float> AttackStarted;
        public event Action<AttackType, float> AttackExecuted;
        public event Action<float> CastStarted;
        /// <summary>A delayed hit was dropped (death, or a dodge during its windup).</summary>
        public event Action AttackCancelled;

        void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            visual = GetComponent<PlayerWeaponVisual>();
            WatchDodges();
        }

        void WatchDodges()
        {
            if (dodgeSource != controller)
            {
                if (dodgeSource != null) dodgeSource.Dodged -= OnDodged;
                dodgeSource = controller;
                if (dodgeSource != null) dodgeSource.Dodged += OnDodged;
            }
            if (deathSource != health)
            {
                if (deathSource != null) deathSource.Died -= OnDied;
                deathSource = health;
                if (deathSource != null) deathSource.Died += OnDied;
            }
        }

        void OnDodged()
        {
            dodges++;
            CancelPending();
        }

        // Death stops time (end screen), so the windup never reaches its impact: cancel now (review I1).
        void OnDied(Health _) => CancelPending();

        /// <summary>The pending hit is lost (HitLands): drop its swing trail now, not at the impact time. Once per windup.</summary>
        void CancelPending()
        {
            if (!casting || pendingCancelled) return;
            pendingCancelled = true;
            AttackCancelled?.Invoke();
        }

        void OnDisable()
        {
            casting = false;
        }

        public void Initialize(PlayerBuild build)
        {
            if (health == null) health = GetComponent<Health>();
            if (controller == null) controller = GetComponent<PlayerController>();
            if (health == null) health = GetComponent<Health>();
            WatchDodges();
            if (input == null) input = GetComponent<PlayerInputReader>();
            if (visual == null) visual = GetComponent<PlayerWeaponVisual>();
            if (visual != null) visual.Init();

            if (Build != null) Build.Changed -= ApplyStats;
            Build = build;
            Build.Changed += ApplyStats;
            if (health != null)
            {
                health.Initialize(build.Stats.MaxHP);
                health.DefenseProvider = () => Build.Stats.Defense;
            }
            ApplyStats();
        }

        void OnDestroy()
        {
            if (Build != null) Build.Changed -= ApplyStats;
            if (dodgeSource != null) dodgeSource.Dodged -= OnDodged;
            if (deathSource != null) deathSource.Died -= OnDied;
        }

        void ApplyStats()
        {
            if (health != null) health.SetMax(Build.Stats.MaxHP);
            if (controller != null) controller.MoveSpeed = Build.Stats.MoveSpeed;
            WeaponEquipped?.Invoke(Build.Weapon);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            AttackCooldownRemaining = Mathf.Max(0f, AttackCooldownRemaining - dt);
            if (Build != null && input.AttackHeld && !controller.IsDodging)
                TryAttack(controller.AimDirection);
        }

        public bool TryAttack(Vector3 direction)
        {
            if (Build == null || health.IsDead || casting || AttackCooldownRemaining > 0f) return false;
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f) direction = transform.forward;
            else direction.Normalize();
            LastAttackDirection = direction;

            var stats = Build.Stats;
            AttackCooldownRemaining = stats.AttackCooldown;
            AttackStarted?.Invoke(stats.AttackType, stats.AttackCooldown);

            float windup = WindupFor(Build.Weapon, stats);
            if (stats.AttackType == AttackType.MagicProjectile && windup > 0f)
                CastStarted?.Invoke(windup);
            if (windup > 0f)
            {
                StartCoroutine(DelayThenFire(direction, stats, windup));
            }
            else
            {
                Fire(direction, stats);
            }
            return true;
        }

        IEnumerator DelayThenFire(Vector3 direction, ComputedStats stats, float delay)
        {
            casting = true;
            pendingCancelled = false;
            int dodgesAtClick = dodges;
            yield return new WaitForSeconds(delay);
            casting = false;
            if (HitLands(health.IsDead, controller != null && controller.IsDodging, dodgesAtClick, dodges))
            {
                if (controller != null) direction = controller.AimDirection;
                Fire(direction, stats);
            }
            else if (!pendingCancelled) AttackCancelled?.Invoke(); // a dodge or death mid-windup already announced it
        }

        void Fire(Vector3 direction, ComputedStats stats)
        {
            LastAttackDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : transform.forward;
            var weapon = Build?.Weapon;
            var proj = (weapon != null && weapon.projectilePrefab != null)
                ? weapon.projectilePrefab
                : projectilePrefab;

            var hitVfx = weapon != null ? weapon.hitVfxPrefab : null;

            if (visual == null) visual = GetComponent<PlayerWeaponVisual>();
            Vector3? customSpawn = visual != null ? visual.GetAttackOrigin(direction, stats.AttackType) : null;

            // Ranged shots fly from where they leave the weapon to the crosshair point, in 3D (Skyrim-style aim).
            Vector3? shotDirection = null;
            if (controller != null && (stats.AttackType == AttackType.Projectile || stats.AttackType == AttackType.MagicProjectile))
            {
                Vector3 spawn = customSpawn ?? transform.position + Vector3.up * WeaponAttackExecutor.ProjectileHeight + direction * 0.7f;
                shotDirection = Razef.Core.CameraMath.ShotDirection(spawn, controller.AimPoint, controller.AimForward);
                customSpawn = spawn;
            }

            WeaponAttackExecutor.Execute(new AttackRequest
            {
                Stats = stats,
                Origin = transform.position,
                Direction = direction,
                Instigator = gameObject,
                Team = Team.Player,
                ProjectilePrefab = proj,
                HitVfxPrefab = hitVfx,
                OnDamageDealt = OnDamageDealt,
                SpawnPosition = customSpawn,
                ShotDirection = shotDirection,
            });
            AttackExecuted?.Invoke(stats.AttackType, stats.AttackCooldown);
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
                AttackDirection = LastAttackDirection,
                DodgeCooldownRemaining = controller.DodgeCooldownRemaining,
            };
        }
    }
}
