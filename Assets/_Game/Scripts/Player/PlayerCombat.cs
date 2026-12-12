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
        PlayerBlock block;
        readonly BowShot bow = new BowShot();
        readonly HammerCharge hammer = new HammerCharge();
        readonly SpearLunge lunge = new SpearLunge();
        readonly SwordCombo combo = new SwordCombo(); // the sword's and the fists' chain
        float sinceReady;          // seconds since the attack cooldown ran out (the combo's window)
        bool attackWasHeld;
        WeaponDefinition lastWeapon;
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
        /// <summary>The attack being thrown: its windup, clip, combo hit and scaling (spec 2026-12-11).</summary>
        public AttackPlan CurrentAttack { get; private set; } = AttackPlan.Plain(0f, 0);
        /// <summary>The stats of the attack being thrown, scaled by its plan; null before the first attack.</summary>
        public ComputedStats CurrentStats { get; private set; }
        /// <summary>A windup is running (its hit hasn't landed yet).</summary>
        public bool AttackPending => pending.Active;
        /// <summary>The bow's string is being drawn (spec 2026-12-11 §1).</summary>
        public bool IsDrawing => bow.Drawing;
        /// <summary>How far the bow is drawn, 0..1.</summary>
        public float DrawFraction => bow.Draw;
        /// <summary>The hammer is being charged (spec 2026-12-12 ciri khas §2).</summary>
        public bool IsCharging => hammer.Drawing;
        /// <summary>Attack is held back, by the bow or the hammer, and how far (the ring around the crosshair).</summary>
        public bool IsHolding => bow.Drawing || hammer.Drawing;
        public float HoldFraction => hammer.Drawing ? hammer.Draw : bow.Draw;
        /// <summary>The combo's last hit (1..3), 0 when it starts over.</summary>
        public int ComboStep => combo.Step;
        public PlayerBlock Block => block;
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
        /// (<see cref="PendingAttack"/>), and HP keeps its share of the new Max HP.
        /// <paramref name="fromMenu"/>: the inventory pauses the game, so the swap gap would never run out there.</summary>
        public bool TrySwap(bool fromMenu = false)
        {
            if (Build == null || health == null || !CanSwap(Build.HasReserve, health.IsDead, fromMenu ? 0f : swapCooldown)) return false;
            swapping = true;
            try { Build.Swap(); }
            finally { swapping = false; }
            swapCooldown = SwapGap;
            Swapped?.Invoke();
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
        /// <summary>The reserve weapon was taken in hand (spec 2026-12-11 §4).</summary>
        public event Action Swapped;

        void Awake()
        {
            health = GetComponent<Health>();
            controller = GetComponent<PlayerController>();
            input = GetComponent<PlayerInputReader>();
            visual = GetComponent<PlayerWeaponVisual>();
            if (!TryGetComponent(out hitStop)) hitStop = gameObject.AddComponent<HitStop>();
            if (!TryGetComponent(out block)) block = gameObject.AddComponent<PlayerBlock>();
            if (!TryGetComponent<StaffBlastPreview>(out _)) gameObject.AddComponent<StaffBlastPreview>();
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
            CancelHold();
            combo.Reset();
        }

        void CancelHold()
        {
            bow.Cancel();
            hammer.Cancel();
        }

        // Death stops time (end screen), so the windup never reaches its impact: cancel now (review I1).
        void OnDied(Health _)
        {
            CancelPending();
            CancelHold();
            lunge.Reset();
            combo.Reset();
        }

        /// <summary>The pending hit is lost (HitLands): drop its swing trail now, not at the impact time. Once per windup.</summary>
        void CancelPending()
        {
            if (pending.Cancel())
            {
                combo.Reset();
                AttackCancelled?.Invoke();
            }
        }

        void OnDisable()
        {
            pending.Reset();
            CancelHold();
            lunge.Reset();
            combo.Reset();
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
            if (block == null) TryGetComponent(out block);
            if (block != null) block.Refill();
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
            if (Build.Weapon != lastWeapon)
            {
                lastWeapon = Build.Weapon;
                CancelHold();
                lunge.Reset();
                combo.Reset();
            }
            WeaponEquipped?.Invoke(Build.Weapon);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            bool held = input != null && input.AttackHeld;
            if (dt <= 0f)
            {
                // A menu opened mid-draw (pause, MathGate): the arrow is dropped, and a click that closes the menu
                // doesn't start a new draw (spec 2026-12-11 §1).
                CancelHold();
                attackWasHeld = held;
                return;
            }
            if (AttackCooldownRemaining > 0f)
            {
                AttackCooldownRemaining = Mathf.Max(0f, AttackCooldownRemaining - dt);
                sinceReady = 0f;
            }
            else sinceReady += dt;
            swapCooldown = Mathf.Max(0f, swapCooldown - dt);
            if (Build != null && input.SwapPressed) TrySwap();
            if (Build == null) return;

            bool pressed = held && !attackWasHeld;
            attackWasHeld = held;
            string id = Build.Weapon != null ? Build.Weapon.id : null;
            if (Build.Weapon != null && Build.Weapon.heldInLeftHand) UpdateBow(dt, held);
            else if (id == HammerCharge.WeaponId) UpdateHammer(dt, held);
            else if (id == SpearLunge.WeaponId && lunge.Tick(dt, controller.IsDodging, pressed, CanAttackNow)) ThrowLunge();
            else if (held && !controller.IsDodging)
                TryAttack(controller.AimDirection);
        }

        bool CanAttackNow => !health.IsDead && !pending.Active && AttackCooldownRemaining <= 0f && (block == null || !block.IsBlocking);

        /// <summary>Hold to charge, release to slam (spec 2026-12-12 ciri khas §2); raising the guard drops the charge.</summary>
        void UpdateHammer(float dt, bool held)
        {
            bool guard = block != null && block.IsBlocking;
            if (hammer.Drawing)
            {
                if (health.IsDead || controller.IsDodging || guard) hammer.Cancel();
                else if (held) hammer.Tick(dt);
                else Slam(hammer.Release());
                return;
            }
            if (held && !guard && CanDraw(health.IsDead, controller.IsDodging, pending.Active, AttackCooldownRemaining)) hammer.Begin();
        }

        void Slam(float charge)
        {
            var slam = AttackPlan.Plain(WindupFor(Build.Weapon, Build.Stats), Build.Weapon.attackAnimation);
            Begin(controller.AimDirection, Build.Stats, HammerCharge.Plan(slam, charge, Build.Stats.Knockback));
        }

        /// <summary>The thrust out of a dodge: the player dashes at the target while the spear comes forward
        /// (spec 2026-12-12 ciri khas §3).</summary>
        void ThrowLunge()
        {
            var direction = controller.AimDirection;
            controller.Lunge(direction, SpearLunge.Distance, SpearLunge.Windup);
            Begin(direction, Build.Stats, SpearLunge.Plan(Build.Weapon.attackAnimation));
        }

        /// <summary>Hold to draw, release to shoot (spec 2026-12-11 §1). Holding through the cooldown draws the next arrow.</summary>
        void UpdateBow(float dt, bool held)
        {
            if (bow.Drawing)
            {
                if (health.IsDead || controller.IsDodging) bow.Cancel();
                else if (held) bow.Tick(dt);
                else FireBow(bow.Release());
                return;
            }
            if (held && CanDraw(health.IsDead, controller.IsDodging, pending.Active, AttackCooldownRemaining)) bow.Begin();
        }

        public static bool CanDraw(bool dead, bool dodging, bool pendingAttack, float cooldown) =>
            !dead && !dodging && !pendingAttack && cooldown <= 0f;

        /// <summary>Lets the arrow go with the string drawn <paramref name="draw"/> (0..1): no windup, the draw was it.</summary>
        public bool FireBow(float draw)
        {
            if (Build == null || health.IsDead || pending.Active || AttackCooldownRemaining > 0f) return false;
            var stats = Build.Stats;
            var plan = AttackPlan.Plain(0f, Build.Weapon != null ? Build.Weapon.attackAnimation : Razef.Characters.CharacterAnimator.RangedAttack);
            plan.DamageScale = BowShot.DamageScale(draw);
            plan.SpeedScale = BowShot.SpeedScale(draw);
            Begin(controller != null ? controller.AimDirection : transform.forward, stats, plan);
            return true;
        }

        public bool TryAttack(Vector3 direction)
        {
            if (Build == null || health.IsDead || pending.Active || AttackCooldownRemaining > 0f) return false;
            if (block != null && block.IsBlocking) return false;
            var stats = Build.Stats;
            if (Build.Weapon != null && Build.Weapon.heldInLeftHand)
            {
                // Scripted checks and a direct call: a full draw.
                var full = AttackPlan.Plain(0f, Build.Weapon.attackAnimation);
                full.DamageScale = BowShot.DamageScale(1f);
                Begin(direction, stats, full);
                return true;
            }
            Begin(direction, stats, PlanFor(Build.Weapon, stats));
            return true;
        }

        /// <summary>The next attack's plan: the weapon's windup and clip, and for the sword and fists their combo hit.</summary>
        AttackPlan PlanFor(WeaponDefinition weapon, ComputedStats stats)
        {
            var plan = AttackPlan.Plain(WindupFor(weapon, stats), weapon != null ? weapon.attackAnimation : 0);
            if (weapon != null && weapon.id == FistCombo.WeaponId) return FistCombo.Plan(plan, combo.Next(sinceReady));
            if (weapon == null || weapon.id != SwordCombo.WeaponId) return plan;
            plan.ComboStep = combo.Next(sinceReady);
            if (plan.ComboStep == SwordCombo.Finisher)
            {
                plan.Windup = SwordCombo.FinisherWindup;
                plan.Animation = SwordCombo.FinisherAnimation;
                plan.DamageScale = SwordCombo.FinisherDamage;
                plan.KnockbackAdd = SwordCombo.FinisherKnockback;
                plan.HitStopScale = SwordCombo.FinisherHitStop;
            }
            return plan;
        }

        void Begin(Vector3 direction, ComputedStats stats, AttackPlan plan)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude < 1e-6f) direction = transform.forward;
            else direction.Normalize();
            LastAttackDirection = direction;

            float cooldown = stats.AttackCooldown * plan.CooldownScale;
            AttackCooldownRemaining = cooldown;
            sinceReady = 0f;
            CurrentAttack = plan;
            var shot = plan.Scales ? stats.Scaled(plan.DamageScale, plan.SpeedScale, plan.KnockbackAdd, plan.AreaScale) : stats;
            CurrentStats = shot;
            AttackStarted?.Invoke(stats.AttackType, cooldown);

            float windup = plan.Windup;
            if (stats.AttackType == AttackType.MagicProjectile && windup > 0f)
                CastStarted?.Invoke(windup);
            if (windup > 0f) StartCoroutine(DelayThenFire(direction, shot, windup));
            else Fire(direction, shot);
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
            float hitStopScale = CurrentAttack.HitStopScale > 0f ? CurrentAttack.HitStopScale : 1f;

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
                OnDamageDealt = (target, dealt) => OnDamageDealt(target, dealt, weapon, swing, hitStopScale),
                SpawnPosition = customSpawn,
                ShotDirection = shotDirection,
                Stagger = CurrentAttack.Stagger,
            });
            AttackExecuted?.Invoke(stats.AttackType, stats.AttackCooldown);
        }

        void OnDamageDealt(Health target, float amount, WeaponDefinition weapon, int swing, float hitStopScale)
        {
            var hit = MakeHit(target, amount, weapon);
            DamageDealt?.Invoke(amount);
            if (Build.Stats.Lifesteal > 0f) health.Heal(amount * Build.Stats.Lifesteal);
            if (weapon != null) HitWeight(target, weapon, swing, hitStopScale);
            HitLanded?.Invoke(hit);
        }

        /// <summary>Melee weight (spec 2026-12-08 konfirmasi kena §3.4–3.5): the player's and the target's animations
        /// pause for the weapon's hit-stop, and the hammer shakes the camera once per swing.</summary>
        void HitWeight(Health target, WeaponDefinition weapon, int swing, float hitStopScale)
        {
            if (weapon.hitStop > 0f && hitStop != null)
            {
                float hold = weapon.hitStop * hitStopScale;
                hitStop.Freeze(ModelAnimator(gameObject), hold);
                if (target != null) hitStop.Freeze(ModelAnimator(target.gameObject), hold);
            }
            if (weapon.hitShake > 0f && swing != lastShakenSwing)
            {
                lastShakenSwing = swing;
                var cam = controller != null && controller.AimCamera != null ? controller.AimCamera : Camera.main;
                if (cam != null && cam.TryGetComponent<Razef.Core.CameraFollow>(out var follow))
                    follow.Shake(weapon.hitShake * hitStopScale, HitShakeDuration);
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
