using System;
using System.Collections;
using Razef.Characters;
using Razef.Combat;
using Razef.Core;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Enemy melee strikes (telegraphed by the model glowing white and winding up its attack animation) and
    /// projectile shots.</summary>
    public class EnemyAttack : MonoBehaviour
    {
        const float MeleeReachAllowance = 0.5f;
        const float MeleeConeDeg = 120f;
        const float Recovery = 0.15f;
        /// <summary>A shot plays its attack animation over this long (the projectile leaves at the start).</summary>
        const float ShotAnimation = 0.6f;
        static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");
        static readonly Color Telegraph = new Color(0.75f, 0.75f, 0.75f);
        /// <summary>The attack glow (melee windup, telegraphed shot, feint).</summary>
        public static Color TelegraphColor => Telegraph;
        /// <summary>Seconds a hit flash takes to fade from white (spec 2026-12-08 konfirmasi kena §3.3).</summary>
        public const float FlashLife = 0.1f;

        /// <summary>Body emission: white for a fresh hit (<paramref name="flash"/> 1), fading to the telegraph glow if
        /// one is on, otherwise to black, so a flash never switches a telegraph off.</summary>
        public static Color GlowColor(bool telegraph, float flash) =>
            Color.Lerp(telegraph ? Telegraph : Color.black, Color.white, Mathf.Clamp01(flash));

        [Tooltip("Renderers that glow during a melee windup (their materials need the _EMISSION keyword).")]
        public Renderer[] bodies = new Renderer[0];
        public Projectile projectilePrefab;

        Health target;
        MaterialPropertyBlock block;
        CharacterAnimator animator;
        Health health;
        bool glowing;

        /// <summary>Seconds left of the current hit flash.</summary>
        public float FlashRemaining { get; private set; }

        public bool IsBusy { get; private set; }
        public float LastAttackTime { get; private set; } = float.NegativeInfinity;

        public void Configure(Health player)
        {
            target = player;
            animator = GetComponent<CharacterAnimator>();
            var own = GetComponent<Health>();
            if (own != health)
            {
                if (health != null) { health.Damaged -= OnDamaged; health.Died -= OnDied; }
                health = own;
                if (health != null) { health.Damaged += OnDamaged; health.Died += OnDied; }
            }
            SetGlow(false);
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

        public void StartMelee(float windup, float range, float damage, float multiplier, bool backstab)
        {
            if (IsBusy || target == null) return;
            StartCoroutine(Melee(windup, range, damage * multiplier, backstab));
        }

        IEnumerator Melee(float windup, float range, float damage, bool backstab)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            SetGlow(true);
            if (animator != null) animator.PlayAttack(0, windup + Recovery);
            if (windup > 0f) yield return new WaitForSeconds(windup);
            SetGlow(false);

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

        /// <summary>Boss strike (design doc §18): telegraphs its area on the floor and glows for the windup, then hits
        /// the player if they are still inside and no obstacle is in between. The direction locks when the windup
        /// starts, so stepping out of the cone dodges it. <paramref name="landed"/> runs as it lands (origin, facing).</summary>
        public void StartArea(AreaStrike strike, float windupScale, Action<Vector3, Vector3> landed = null)
        {
            if (IsBusy || target == null) return;
            StartCoroutine(Area(strike, strike.windup * windupScale, landed));
        }

        IEnumerator Area(AreaStrike strike, float windup, Action<Vector3, Vector3> landed)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            Vector3 origin = transform.position;
            Vector3 forward = transform.forward;
            var telegraph = GetComponent<AreaTelegraph>();
            if (telegraph != null) telegraph.Show(origin, forward, strike.range, strike.angle);
            SetGlow(true);
            if (animator != null) animator.PlayAttack(strike.animIndex, windup + AreaRecovery);
            if (windup > 0f) yield return new WaitForSeconds(windup);
            SetGlow(false);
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

        /// <summary>The phase-2 roar: plays the roar animation and does nothing else for <paramref name="seconds"/>.</summary>
        public void Roar(float seconds, int animIndex)
        {
            Cancel();
            StartCoroutine(RoarFor(seconds, animIndex));
        }

        IEnumerator RoarFor(float seconds, int animIndex)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            if (animator != null) animator.PlayAttack(animIndex, seconds);
            yield return new WaitForSeconds(seconds);
            IsBusy = false;
        }

        /// <summary>Telegraphed shot (design doc §7.5): glows for <paramref name="windup"/>, then fires at the point
        /// <paramref name="aim"/> returns at that moment (so the aim can lead the player's latest movement).</summary>
        // count > 1 fires a fan spreadDeg apart (suppressing burst, design doc §7.6).
        public void StartShot(float windup, Func<Vector3> aim, float damage, float speed, float range, int count = 1, float spreadDeg = 0f)
        {
            if (IsBusy || target == null) return;
            if (windup <= 0f) { Fan(aim(), damage, speed, range, count, spreadDeg); return; }
            StartCoroutine(Shot(windup, aim, damage, speed, range, count, spreadDeg));
        }

        IEnumerator Shot(float windup, Func<Vector3> aim, float damage, float speed, float range, int count, float spreadDeg)
        {
            IsBusy = true;
            LastAttackTime = Time.time;
            SetGlow(true);
            yield return new WaitForSeconds(windup);
            SetGlow(false);
            if (target != null && !target.IsDead) Fan(aim(), damage, speed, range, count, spreadDeg);
            IsBusy = false;
        }

        void Fan(Vector3 targetPoint, float damage, float speed, float range, int count, float spreadDeg)
        {
            for (int i = 0; i < Mathf.Max(1, count); i++)
                FireProjectile(targetPoint, damage, speed, range, (i - (count - 1) * 0.5f) * spreadDeg);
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

        public void FireProjectile(Vector3 targetPoint, float damage, float speed, float range, float angleOffset = 0f)
        {
            if (projectilePrefab == null) return;
            LastAttackTime = Time.time;
            if (animator != null) animator.PlayAttack(0, ShotAnimation);
            Vector3 dir = targetPoint - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
            dir = Quaternion.Euler(0f, angleOffset, 0f) * dir;
            var p = Instantiate(projectilePrefab);
            p.Launch(transform.position + Vector3.up * WeaponAttackExecutor.ProjectileHeight + dir * 0.7f, dir, new ProjectileSpec
            {
                Team = Team.Enemy,
                Damage = damage,
                Speed = speed,
                MaxDistance = range + 2f,
                Instigator = gameObject,
            });
        }

        public void Cancel()
        {
            StopAllCoroutines();
            IsBusy = false;
            SetGlow(false);
            var telegraph = GetComponent<AreaTelegraph>();
            if (telegraph != null) telegraph.Hide();
        }

        /// <summary>Shows the attack glow without attacking (Flanker feint, design doc §7.6).</summary>
        public void ShowTelegraph(bool on)
        {
            if (!IsBusy) SetGlow(on);
        }

        void SetGlow(bool on)
        {
            glowing = on;
            ApplyGlow();
        }

        void ApplyGlow()
        {
            if (bodies == null) return;
            block ??= new MaterialPropertyBlock();
            Color c = GlowColor(glowing, FlashRemaining / FlashLife);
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
