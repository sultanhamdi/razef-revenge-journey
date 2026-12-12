using System;
using System.Collections;
using Razef.Characters;
using Razef.Combat;
using Razef.Core;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Enemy melee strikes, boss area strikes, and projectile shots. Visual telegraphs and attack effects are
    /// driven by <see cref="EnemyAttackVfx"/>; body emission on <see cref="bodies"/> is reserved strictly for the brief
    /// 0.1 s hit-confirmation flash when the enemy takes damage.</summary>
    public class EnemyAttack : MonoBehaviour
    {
        const float MeleeReachAllowance = 0.5f;
        const float MeleeConeDeg = 120f;
        const float Recovery = 0.15f;
        /// <summary>Fallback duration when a shot has no windup.</summary>
        const float ShotAnimation = 0.6f;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        /// <summary>Seconds a hit flash takes to fade from white (spec 2026-12-08 konfirmasi kena §3.3).</summary>
        public const float FlashLife = 0.1f;

        /// <summary>Body emission: white for a fresh hit (<paramref name="flash"/> 1), fading to black. Attack
        /// telegraphs no longer turn the enemy's body solid white (handled by <see cref="EnemyAttackVfx"/>).</summary>
        public static Color GlowColor(float flash) =>
            Color.Lerp(Color.black, Color.white, Mathf.Clamp01(flash));

        [Tooltip("Renderers that flash white briefly when hit (their materials need the _EMISSION keyword).")]
        public Renderer[] bodies = new Renderer[0];
        public Projectile projectilePrefab;

        Health target;
        MaterialPropertyBlock block;
        CharacterAnimator animator;
        EnemyAttackVfx attackVfx;
        Health health;

        /// <summary>Seconds left of the current hit flash.</summary>
        public float FlashRemaining { get; private set; }

        public bool IsBusy { get; private set; }
        public float LastAttackTime { get; private set; } = float.NegativeInfinity;

        public void Configure(Health player)
        {
            target = player;
            animator = GetComponent<CharacterAnimator>();
            attackVfx = GetComponent<EnemyAttackVfx>();
            var own = GetComponent<Health>();
            if (own != health)
            {
                if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDied; }
                health = own;
                if (health != null) { health.Damaged += OnDamaged; health.Died += OnDied; }
            }
            ApplyGlow();
        }

        void OnDestroy()
        {
            if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDied; }
        }

        // EnemyBrain detaches the model as a corpse and destroys this object right after: a flash left on would keep
        // the corpse white for good, so a killing blow drops it (the crosshair's kill marker carries that hit).
        void OnDied(Health _)
        {
            FlashRemaining = 0f;
            ApplyGlow();
        }

        void OnDamaged(DamageInfo _, float dealt)
        {
            if (dealt <= 0f) return;
            FlashRemaining = FlashLife;
            ApplyGlow();
        }

        void Update()
        {
            if (FlashRemaining <= 0f) return;
            FlashRemaining = Mathf.Max(0f, FlashRemaining - Time.deltaTime);
            ApplyGlow();
        }

        public void StartMelee(float windup, float range, float damage, float multiplier, bool backstab, int animIndex = 0)
        {
            if (IsBusy || target == null) return;
            StartCoroutine(Melee(windup, range, damage * multiplier, backstab, animIndex));
        }

        IEnumerator Melee(float windup, float range, float damage, bool backstab, int animIndex)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            bool enhanced = backstab || (attackVfx != null && attackVfx.isElite);
            attackVfx?.BeginTelegraph(enhanced ? EnemyTelegraphKind.MeleeEnhanced : EnemyTelegraphKind.Melee, windup);
            if (animator != null)
            {
                if (windup > 0f) animator.PlayAttackAt(animIndex, windup);
                else animator.PlayAttack(animIndex, Recovery);
            }
            if (windup > 0f) yield return new WaitForSeconds(windup);
            attackVfx?.EndTelegraph();
            attackVfx?.TriggerMeleeImpact(enhanced, transform.position, transform.forward, range);

            PushProps(transform.position, range + MeleeReachAllowance, transform.forward, 4f);
            if (target != null && !target.IsDead)
            {
                Vector3 to = target.transform.position - transform.position;
                to.y = 0f;
                if (to.magnitude <= range + MeleeReachAllowance && Vector3.Angle(transform.forward, to) <= MeleeConeDeg * 0.5f)
                {
                    target.ApplyDamage(new DamageInfo
                    {
                        Amount = damage,
                        SourcePosition = transform.position,
                        Instigator = gameObject,
                        IsBackstab = backstab,
                    });
                }
            }

            yield return new WaitForSeconds(Recovery);
            IsBusy = false;
        }

        const float ChestHeight = 1.2f;
        const float AreaRecovery = 0.35f;

        /// <summary>Boss strike (design doc §18): telegraphs its area on the floor and charges its attack VFX for the
        /// windup, then hits the player if they are still inside and no obstacle is in between. The direction locks when
        /// the windup starts, so stepping out of the cone dodges it. <paramref name="landed"/> runs as it lands (origin, facing).</summary>
        public void StartArea(AreaStrike strike, float windupScale, Action<Vector3, Vector3> landed = null)
        {
            if (IsBusy || target == null) return;
            StartCoroutine(Area(strike, strike.windup * windupScale, landed));
        }

        static EnemyTelegraphKind BossTelegraphFor(int animIndex) => animIndex switch
        {
            0 => EnemyTelegraphKind.BossClaw,
            1 => EnemyTelegraphKind.BossBreath,
            _ => EnemyTelegraphKind.BossGust,
        };

        IEnumerator Area(AreaStrike strike, float windup, Action<Vector3, Vector3> landed)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            var telegraph = GetComponent<AreaTelegraph>();
            if (telegraph != null) telegraph.Show(origin, forward, strike.range, strike.angle);
            attackVfx?.BeginTelegraph(BossTelegraphFor(strike.animIndex), windup);
            if (animator != null)
            {
                if (windup > 0f) animator.PlayAttackAt(strike.animIndex, windup);
                else animator.PlayAttack(strike.animIndex, AreaRecovery);
            }
            if (windup > 0f) yield return new WaitForSeconds(windup);
            attackVfx?.EndTelegraph();
            if (telegraph != null) telegraph.Hide();

            origin = transform.position;
            PushProps(origin, strike.range, forward, 6f);
            if (strike.vfx != null)
            {
                var vfx = Instantiate(strike.vfx, origin + Vector3.up * 0.1f, Quaternion.LookRotation(forward));
                Destroy(vfx, 3f);
            }
            if (target != null && !target.IsDead && AreaStrike.Hits(origin, forward, target.transform.position, strike.range, strike.angle)
                && !Physics.Linecast(origin + Vector3.up * ChestHeight, target.transform.position + Vector3.up * ChestHeight,
                    Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore))
            {
                float dealt = target.ApplyDamage(new DamageInfo { Amount = strike.damage, SourcePosition = origin, Instigator = gameObject });
                if (dealt > 0f && strike.knockback > 0f && target.TryGetComponent<IKnockbackReceiver>(out var receiver))
                    receiver.ApplyKnockback(target.transform.position - origin, strike.knockback);
            }
            landed?.Invoke(origin, forward);

            yield return new WaitForSeconds(AreaRecovery);
            IsBusy = false;
        }

        /// <summary>The phase-2 roar: plays the roar animation and bursts fiery aura for <paramref name="seconds"/>.</summary>
        public void Roar(float seconds, int animIndex)
        {
            Cancel();
            StartCoroutine(RoarFor(seconds, animIndex));
        }

        IEnumerator RoarFor(float seconds, int animIndex)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            attackVfx?.TriggerRoar();
            if (animator != null) animator.PlayAttack(animIndex, seconds);
            yield return new WaitForSeconds(seconds);
            IsBusy = false;
        }

        /// <summary>Telegraphed shot (design doc §7.5): charges the staff tip and plays the cast animation during
        /// <paramref name="windup"/>, then fires from the staff tip at the point <paramref name="aim"/> returns at that
        /// moment (so the aim can lead the player's latest movement).</summary>
        // count > 1 fires a fan spreadDeg apart (suppressing burst, design doc §7.6).
        public void StartShot(float windup, Func<Vector3> aim, float damage, float speed, float range, int count = 1, float spreadDeg = 0f)
        {
            if (IsBusy || target == null) return;
            if (windup <= 0f)
            {
                if (animator != null) animator.PlayAttack(0, ShotAnimation);
                Fan(aim(), damage, speed, range, count, spreadDeg);
                return;
            }
            StartCoroutine(Shot(windup, aim, damage, speed, range, count, spreadDeg));
        }

        IEnumerator Shot(float windup, Func<Vector3> aim, float damage, float speed, float range, int count, float spreadDeg)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            bool suppress = count > 1;
            attackVfx?.BeginTelegraph(suppress ? EnemyTelegraphKind.ShotSuppress : EnemyTelegraphKind.Shot, windup);
            if (animator != null) animator.PlayAttackAt(0, windup);
            yield return new WaitForSeconds(windup);
            attackVfx?.EndTelegraph();
            if (target != null && !target.IsDead) Fan(aim(), damage, speed, range, count, spreadDeg);
            IsBusy = false;
        }

        void Fan(Vector3 targetPoint, float damage, float speed, float range, int count, float spreadDeg)
        {
            int n = Mathf.Max(1, count);
            Vector3 muzzle = MuzzlePosition();
            Vector3 centerDir = AimDirectionFrom(muzzle, targetPoint);
            attackVfx?.TriggerShotRelease(muzzle, centerDir, n > 1);
            for (int i = 0; i < n; i++)
                FireProjectile(targetPoint, damage, speed, range, (i - (n - 1) * 0.5f) * spreadDeg, muzzle);
        }

        Vector3 MuzzlePosition()
        {
            Vector3 chest = transform.position + Vector3.up * WeaponAttackExecutor.ProjectileHeight;
            return attackVfx != null ? attackVfx.GetMuzzlePosition(chest) : chest + transform.forward * 0.7f;
        }

        Vector3 AimDirectionFrom(Vector3 muzzle, Vector3 targetPoint)
        {
            Vector3 dir = targetPoint - muzzle;
            if (dir.sqrMagnitude <= 1e-6f) dir = transform.forward;
            else dir.Normalize();
            return dir;
        }

        void PushProps(Vector3 origin, float range, Vector3 direction, float force)
        {
            foreach (var collider in Physics.OverlapSphere(origin + Vector3.up * 0.8f, range,
                         Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore))
            {
                var prop = collider.GetComponentInParent<DungeonPhysicsProp>();
                if (prop == null) continue;
                Vector3 to = collider.bounds.center - origin;
                to.y = 0f;
                if (to.magnitude > range || Vector3.Angle(direction, to) > MeleeConeDeg * 0.5f)
                    continue;
                prop.Push(to.sqrMagnitude > 1e-4f ? to.normalized : direction, force);
            }
        }

        public void FireProjectile(Vector3 targetPoint, float damage, float speed, float range, float angleOffset = 0f, Vector3? muzzleOverride = null)
        {
            if (projectilePrefab == null) return;
            LastAttackTime = Time.time;
            Vector3 muzzle = muzzleOverride ?? MuzzlePosition();
            Vector3 dir = AimDirectionFrom(muzzle, targetPoint);
            dir = Quaternion.Euler(0f, angleOffset, 0f) * dir;
            var p = Instantiate(projectilePrefab);
            p.Launch(muzzle, dir, new ProjectileSpec
            {
                Team = Team.Enemy,
                Damage = damage,
                Speed = speed,
                MaxDistance = range + 2f,
                Instigator = gameObject,
                KeepPitch = true,
            });
        }

        public void Cancel()
        {
            StopAllCoroutines();
            IsBusy = false;
            attackVfx?.CancelAll();
            var telegraph = GetComponent<AreaTelegraph>();
            if (telegraph != null) telegraph.Hide();
        }

        /// <summary>Shows the weapon telegraph without attacking (Flanker feint, design doc §7.6).</summary>
        public void ShowTelegraph(bool on)
        {
            if (IsBusy) return;
            if (on) attackVfx?.BeginTelegraph(EnemyTelegraphKind.Feint, 0.5f);
            else attackVfx?.EndTelegraph();
        }

        void ApplyGlow()
        {
            if (bodies == null) return;
            block ??= new MaterialPropertyBlock();
            Color c = GlowColor(FlashRemaining / FlashLife);
            foreach (var body in bodies)
            {
                if (body == null) continue;
                body.GetPropertyBlock(block);
                block.SetColor(EmissionColor, c);
                body.SetPropertyBlock(block);
            }
        }
    }
}
