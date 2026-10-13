using System;
using System.Collections.Generic;
using Razef.Core;
using UnityEngine;

namespace Razef.Combat
{
    public struct ProjectileSpec
    {
        public Team Team;
        public float Damage;
        public float Speed;
        public float MaxDistance;
        public float ExplosionRadius;
        public float HomingAngle;
        public float Knockback;
        public GameObject Instigator;
        public Action<float> OnDamageDealt;
    }

    /// <summary>Kinematic projectile: sphere-casts each frame against obstacles and the opposing team.</summary>
    public class Projectile : MonoBehaviour
    {
        const float Radius = 0.2f;
        const float HomingSearchRadius = 15f;
        const float HomingTurnRate = Mathf.PI * 2f; // 360°/s

        ProjectileSpec spec;
        Vector3 direction;
        float travelled;
        bool launched;
        int targetMask;
        int blockMask;

        public void Launch(Vector3 position, Vector3 dir, ProjectileSpec projectileSpec)
        {
            spec = projectileSpec;
            dir.y = 0f;
            direction = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(direction));
            targetMask = Layers.Mask(spec.Team == Team.Player ? Layers.Enemy : Layers.Player);
            blockMask = targetMask | Layers.Mask(Layers.Obstacle);
            launched = true;
        }

        void Update()
        {
            if (!launched) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;

            // Point-blank: already overlapping something.
            var overlap = Physics.OverlapSphere(transform.position, Radius, blockMask, QueryTriggerInteraction.Ignore);
            if (overlap.Length > 0) { Impact(overlap[0]); return; }

            if (spec.HomingAngle > 0f) Steer(dt);

            float step = Mathf.Min(spec.Speed * dt, spec.MaxDistance - travelled);
            if (Physics.SphereCast(transform.position, Radius, direction, out var hit, step, blockMask, QueryTriggerInteraction.Ignore))
            {
                transform.position += direction * hit.distance;
                Impact(hit.collider);
                return;
            }

            transform.position += direction * step;
            transform.rotation = Quaternion.LookRotation(direction);
            travelled += step;
            if (travelled >= spec.MaxDistance - 1e-4f)
            {
                if (spec.ExplosionRadius > 0f) Explode();
                Destroy(gameObject);
            }
        }

        void Impact(Collider collider)
        {
            if (spec.ExplosionRadius > 0f)
            {
                Explode();
            }
            else
            {
                var health = collider.GetComponentInParent<Health>();
                if (health != null && health.team != spec.Team) Deal(health);
            }
            Destroy(gameObject);
        }

        void Explode()
        {
            // Measured from slightly behind the impact point so a blast against a wall doesn't start inside it.
            Vector3 center = transform.position - direction * (Radius + 0.1f);
            var seen = new HashSet<Health>();
            foreach (var c in Physics.OverlapSphere(transform.position, spec.ExplosionRadius, targetMask, QueryTriggerInteraction.Ignore))
            {
                var health = c.GetComponentInParent<Health>();
                if (health == null || health.team == spec.Team || !seen.Add(health)) continue;
                Vector3 chest = health.transform.position + Vector3.up;
                if (Physics.Linecast(center, chest, Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore)) continue;
                Deal(health);
            }
        }

        void Deal(Health health)
        {
            float dealt = health.ApplyDamage(new DamageInfo
            {
                Amount = spec.Damage,
                SourcePosition = transform.position,
                Instigator = spec.Instigator,
                Knockback = spec.Knockback,
            });
            if (dealt > 0f) spec.OnDamageDealt?.Invoke(dealt);
            if (spec.Knockback > 0f && health.TryGetComponent<IKnockbackReceiver>(out var receiver))
                receiver.ApplyKnockback(health.transform.position - transform.position, spec.Knockback);
        }

        void Steer(float dt)
        {
            Health best = null;
            float bestDistance = float.PositiveInfinity;
            foreach (var c in Physics.OverlapSphere(transform.position, HomingSearchRadius, targetMask, QueryTriggerInteraction.Ignore))
            {
                var health = c.GetComponentInParent<Health>();
                if (health == null || health.IsDead || health.team == spec.Team) continue;
                Vector3 to = health.transform.position - transform.position;
                to.y = 0f;
                if (Vector3.Angle(direction, to) > spec.HomingAngle * 0.5f) continue;
                if (to.magnitude < bestDistance) { best = health; bestDistance = to.magnitude; }
            }
            if (best == null) return;
            Vector3 target = best.transform.position - transform.position;
            target.y = 0f;
            direction = Vector3.RotateTowards(direction, target.normalized, HomingTurnRate * dt, 0f).normalized;
        }
    }
}
