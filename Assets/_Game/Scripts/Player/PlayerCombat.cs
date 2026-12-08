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
        readonly PendingAttack pending = new PendingAttack();
        int dodges;   // dodges started so far: a dodge during a windup cancels its hit
        PlayerController dodgeSource;
        Health deathSource;
        HitStop hitStop;
        int swings;          // attacks fired so far: the hammer shakes the camera once per swing, not once per enemy
        int lastShakenSwing = -1;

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

        /// <summary>Seconds between two weapon swaps, so a held-down key doesn't flicker the model [Asumsi].</summary>
        public const float SwapGap = 0.3f;

        public static bool CanSwap(bool hasReserve, bool dead, float swapCooldown) => hasReserve && !dead && swapCooldown <= 0f;

        float swapCooldown;
        bool swapping;

        /// <summary>Takes the reserve weapon in hand (Q / RB). The attack cooldown keeps running, a windup is dropped
        /// (<see cref="PendingAttack"/>), and HP keeps its share of the new Max HP.</summary>
        public bool TrySwap()
        {
            if (Build == null || health == null || !CanSwap(Build.HasReserve, health.IsDead, swapCooldown)) return false;
            swapping = true;
            try { Build.Swap(); }
            finally { swapping = false; }
            swapCooldown = SwapGap;
            return true;
        }

        /// <summary>Only ranged weapons (Panah, Tongkat) aim, and never while dead.</summary>
        public static bool CanAim(bool aimHeld, AttackType type, bool dead) =>
            aimHeld && !dead && (type == AttackType.Projectile || type == AttackType.MagicProjectile);

        public event Action<float> DamageDealt;
        /// <summary>Every hit that dealt damage, with its target and whether it killed (spec 2026-12-08 konfirmasi kena).</summary>
        public event Action<HitInfo> HitLanded;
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
            if (!TryGetComponent(out hitStop)) hitStop = gameObject.AddComponent<HitStop>();
            WatchDodges();
        }

        /// <summary>A hit that dealt <paramref name="dealt"/> to <paramref name="target"/> with <paramref name="weapon"/>;
        /// call right after the damage, so <see cref="HitInfo.Killed"/> reads the target's state after it.</summary>
        public static HitInfo MakeHit(Health target, float dealt, WeaponDefinition weapon) => new HitInfo
        {
            Target = target,
            Dealt = dealt,
            Killed = target != null && target.IsDead,
            Weapon = weapon,
        };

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
            if (pending.Cancel()) AttackCancelled?.Invoke();
        }

        void OnDisable()
        {
            pending.Reset();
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
            if (health != null)
            {
                if (swapping) health.SetMaxKeepingPercent(Build.Stats.MaxHP);
                else health.SetMax(Build.Stats.MaxHP);
            }
            if (controller != null) controller.MoveSpeed = Build.Stats.MoveSpeed;
            // A weapon picked at the altar mid-windup: the old swing's hit (and its VFX) is dropped.
            if (pending.OnWeaponChanged(Build.Weapon)) AttackCancelled?.Invoke();
            WeaponEquipped?.Invoke(Build.Weapon);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            AttackCooldownRemaining = Mathf.Max(0f, AttackCooldownRemaining - dt);
            swapCooldown = Mathf.Max(0f, swapCooldown - dt);
            if (Build != null && input.SwapPressed) TrySwap();
            if (Build != null && input.AttackHeld && !controller.IsDodging)
                TryAttack(controller.AimDirection);
        }

        public bool TryAttack(Vector3 direction)
        {
            if (Build == null || health.IsDead || pending.Active || AttackCooldownRemaining > 0f) return false;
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
            pending.Begin(Build.Weapon, dodges);
            yield return new WaitForSeconds(delay);
            switch (pending.End(health.IsDead, controller != null && controller.IsDodging, dodges, Build.Weapon))
            {
                case WindupEnd.Fire:
                    if (controller != null) direction = controller.AimDirection;
                    Fire(direction, stats);
                    break;
                case WindupEnd.Cancelled:
                    AttackCancelled?.Invoke();
                    break;
                // AlreadyCancelled: a dodge, death or new weapon mid-windup already announced it.
            }
        }

        void Fire(Vector3 direction, ComputedStats stats)
        {
            LastAttackDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : transform.forward;
            var weapon = Build?.Weapon;
            var proj = (weapon != null && weapon.projectilePrefab != null)
                ? weapon.projectilePrefab
                : projectilePrefab;

            var hitVfx = weapon != null ? weapon.hitVfxPrefab : null;
            int swing = ++swings;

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
                OnDamageDealt = (target, dealt) => OnDamageDealt(target, dealt, weapon, swing),
                SpawnPosition = customSpawn,
                ShotDirection = shotDirection,
            });
            AttackExecuted?.Invoke(stats.AttackType, stats.AttackCooldown);
        }

        void OnDamageDealt(Health target, float amount, WeaponDefinition weapon, int swing)
        {
            var hit = MakeHit(target, amount, weapon);
            DamageDealt?.Invoke(amount);
            if (Build.Stats.Lifesteal > 0f) health.Heal(amount * Build.Stats.Lifesteal);
            if (weapon != null) HitWeight(target, weapon, swing);
            HitLanded?.Invoke(hit);
        }

        /// <summary>Melee weight (spec 2026-12-08 konfirmasi kena §3.4–3.5): the player's and the target's animations
        /// pause for the weapon's hit-stop, and the hammer shakes the camera once per swing.</summary>
        void HitWeight(Health target, WeaponDefinition weapon, int swing)
        {
            if (weapon.hitStop > 0f && hitStop != null)
            {
                hitStop.Freeze(ModelAnimator(gameObject), weapon.hitStop);
                if (target != null) hitStop.Freeze(ModelAnimator(target.gameObject), weapon.hitStop);
            }
            if (weapon.hitShake > 0f && swing != lastShakenSwing)
            {
                lastShakenSwing = swing;
                var cam = controller != null && controller.AimCamera != null ? controller.AimCamera : Camera.main;
                if (cam != null && cam.TryGetComponent<Razef.Core.CameraFollow>(out var follow))
                    follow.Shake(weapon.hitShake, HitShakeDuration);
            }
        }

        public const float HitShakeDuration = 0.15f;

        static Animator ModelAnimator(GameObject go) =>
            go.TryGetComponent<Razef.Characters.CharacterAnimator>(out var c) && c.animator != null ? c.animator : go.GetComponentInChildren<Animator>();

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
