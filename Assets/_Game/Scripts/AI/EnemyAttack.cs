using System.Collections;
using Razef.Characters;
using Razef.Combat;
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

        [Tooltip("Renderers that glow during a melee windup (their materials need the _EMISSION keyword).")]
        public Renderer[] bodies = new Renderer[0];
        public Projectile projectilePrefab;

        Health target;
        MaterialPropertyBlock block;
        CharacterAnimator animator;

        public bool IsBusy { get; private set; }
        public float LastAttackTime { get; private set; } = float.NegativeInfinity;

        public void Configure(Health player)
        {
            target = player;
            animator = GetComponent<CharacterAnimator>();
            SetGlow(false);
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

        public void FireProjectile(Vector3 targetPoint, float damage, float speed, float range)
        {
            if (projectilePrefab == null) return;
            LastAttackTime = Time.time;
            if (animator != null) animator.PlayAttack(0, ShotAnimation);
            Vector3 dir = targetPoint - transform.position;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : transform.forward;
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
        }

        void SetGlow(bool on)
        {
            block ??= new MaterialPropertyBlock();
            foreach (var body in bodies)
            {
                if (body == null) continue;
                body.GetPropertyBlock(block);
                block.SetColor(EmissionColor, on ? Telegraph : Color.black);
                body.SetPropertyBlock(block);
            }
        }
    }
}
