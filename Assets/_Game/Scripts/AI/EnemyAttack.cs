using System.Collections;
using Razef.Combat;
using UnityEngine;

namespace Razef.AI
{
    /// <summary>Enemy melee strikes (telegraphed by flashing white during the windup) and projectile shots.</summary>
    public class EnemyAttack : MonoBehaviour
    {
        const float MeleeReachAllowance = 0.5f;
        const float MeleeConeDeg = 120f;
        const float Recovery = 0.15f;
        static readonly int BaseColor = Shader.PropertyToID("_BaseColor");

        public Renderer body;
        public Projectile projectilePrefab;

        Color baseColor = Color.red;
        Health target;
        MaterialPropertyBlock block;

        public bool IsBusy { get; private set; }
        public float LastAttackTime { get; private set; } = float.NegativeInfinity;

        public void Configure(Color color, Health player)
        {
            baseColor = color;
            target = player;
            SetBodyColor(baseColor);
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
            SetBodyColor(Color.white);
            if (windup > 0f) yield return new WaitForSeconds(windup);
            SetBodyColor(baseColor);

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
            SetBodyColor(baseColor);
        }

        void SetBodyColor(Color color)
        {
            if (body == null) return;
            block ??= new MaterialPropertyBlock();
            body.GetPropertyBlock(block);
            block.SetColor(BaseColor, color);
            body.SetPropertyBlock(block);
        }
    }
}
