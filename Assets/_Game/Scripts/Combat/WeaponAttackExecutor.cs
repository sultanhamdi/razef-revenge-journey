using System;
using System.Collections.Generic;
using Razef.Core;
using Razef.Stats;
using UnityEngine;

namespace Razef.Combat
{
    public struct AttackRequest
    {
        public ComputedStats Stats;
        /// <summary>Attacker's feet position; projectiles spawn at chest height in front of it.</summary>
        public Vector3 Origin;
        public Vector3 Direction;
        public GameObject Instigator;
        public Team Team;
        public Projectile ProjectilePrefab;
        public GameObject HitVfxPrefab;
        /// <summary>(target, damage actually applied)</summary>
        public Action<Health, float> OnDamageDealt;
        public Vector3? SpawnPosition;
        /// <summary>3D direction for projectiles (the player's crosshair shot); melee shapes keep using the flat
        /// <see cref="Direction"/>. When set, projectiles keep its pitch.</summary>
        public Vector3? ShotDirection;
        /// <summary>Seconds a damaged target is staggered (melee only), 0 for none.</summary>
        public float Stagger;
    }

    /// <summary>Performs one attack of any weapon type (design doc §4).</summary>
    public static class WeaponAttackExecutor
    {
        /// <summary>Melee shapes are measured to the target's centre; this pads them by roughly a body radius.</summary>
        public const float BodyAllowance = 0.4f;
        /// <summary>A body wider than this (only the dragon) is padded by its own radius instead, so it is hit at its
        /// surface rather than only near its centre.</summary>
        public const float LargeBodyRadius = 1f;
        public const float ProjectileHeight = 1.2f;

        public static void Execute(in AttackRequest r)
        {
            var s = r.Stats;
            Vector3 dir = r.Direction;
            dir.y = 0f;
            dir = dir.sqrMagnitude > 1e-6f ? dir.normalized : Vector3.forward;
            int mask = Layers.Mask(r.Team == Team.Player ? Layers.Enemy : Layers.Player);

            if (s.AttackType == AttackType.MeleeArc || s.AttackType == AttackType.Pierce
                || s.AttackType == AttackType.Radial)
                PushProps(r.Origin, dir, s);

            switch (s.AttackType)
            {
                case AttackType.MeleeArc:
                {
                    float reach = s.Range + BodyAllowance;
                    foreach (var h in Targets(r.Origin, reach, mask, r.Team))
                        if (HitMath.IsInArc(r.Origin, dir, h.transform.position, s.Range + Pad(h), s.ArcAngle))
                            Hit(h, r, s.Damage, s.Knockback, dir);
                    break;
                }
                case AttackType.Pierce:
                {
                    float length = s.Range + BodyAllowance;
                    float width = s.PierceWidth + BodyAllowance * 2f;
                    Vector3 mid = r.Origin + dir * (length * 0.5f);
                    foreach (var h in Targets(mid, length * 0.5f + width, mask, r.Team))
                        if (HitMath.IsInPierceLine(r.Origin, dir, h.transform.position, s.Range + Pad(h), s.PierceWidth + Pad(h) * 2f))
                            Hit(h, r, s.Damage, s.Knockback, dir);
                    break;
                }
                case AttackType.Radial:
                {
                    foreach (var h in Targets(r.Origin, s.AoERadius + BodyAllowance, mask, r.Team))
                        Hit(h, r, s.Damage, s.Knockback, h.transform.position - r.Origin);
                    break;
                }
                case AttackType.Projectile:
                {
                    Vector3 shot = r.ShotDirection ?? dir;
                    int count = Mathf.Max(1, s.ProjectileCount);
                    float spread = count > 1 ? s.SpreadAngle : 0f;
                    for (int i = 0; i < count; i++)
                    {
                        float angle = count > 1 ? -spread * 0.5f + spread * i / (count - 1) : 0f;
                        Fire(r, Quaternion.Euler(0f, angle, 0f) * shot, 0f);
                    }
                    break;
                }
                case AttackType.MagicProjectile:
                    Fire(r, r.ShotDirection ?? dir, s.AoERadius);
                    break;
            }
        }

        static void Fire(in AttackRequest r, Vector3 dir, float explosionRadius)
        {
            if (r.ProjectilePrefab == null) return;
            var s = r.Stats;
            var p = UnityEngine.Object.Instantiate(r.ProjectilePrefab);
            Vector3 spawn = r.SpawnPosition ?? (r.Origin + Vector3.up * ProjectileHeight + dir * 0.7f);
            p.Launch(spawn, dir, new ProjectileSpec
            {
                Team = r.Team,
                Damage = s.Damage,
                Speed = s.ProjectileSpeed,
                MaxDistance = s.Range,
                ExplosionRadius = explosionRadius,
                HomingAngle = s.HomingAngle,
                Knockback = s.Knockback,
                Instigator = r.Instigator,
                OnDamageDealt = r.OnDamageDealt,
                KeepPitch = r.ShotDirection.HasValue,
            });
        }

        static void PushProps(Vector3 origin, Vector3 direction, ComputedStats stats)
        {
            float radius = stats.AttackType == AttackType.Radial
                ? stats.AoERadius
                : stats.Range + BodyAllowance;
            float force = stats.AttackType switch
            {
                AttackType.MeleeArc => Mathf.Clamp(stats.Damage * 0.8f, 8f, 18f),
                AttackType.Pierce => Mathf.Clamp(stats.Damage * 0.9f, 10f, 22f),
                AttackType.Radial => Mathf.Clamp(Mathf.Max(stats.Damage * 1.1f, stats.Knockback * 2f), 20f, 36f),
                _ => 0f
            };
            foreach (var collider in Physics.OverlapSphere(origin + Vector3.up * 0.8f, radius,
                         Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore))
            {
                var prop = collider.GetComponentInParent<DungeonPhysicsProp>();
                if (prop == null) continue;
                Vector3 target = collider.bounds.center;
                Vector3 to = target - origin;
                to.y = 0f;
                bool inAttack = stats.AttackType switch
                {
                    AttackType.Radial => to.magnitude <= stats.AoERadius,
                    AttackType.MeleeArc => HitMath.IsInArc(origin, direction, target,
                        stats.Range, stats.ArcAngle),
                    AttackType.Pierce => HitMath.IsInPierceLine(origin, direction, target,
                        stats.Range, stats.PierceWidth),
                    _ => false
                };
                if (!inAttack) continue;
                prop.Push(to.sqrMagnitude > 1e-4f ? to.normalized : direction, force);
            }
        }

        /// <summary>How far past a melee shape's range a target's centre may be: <see cref="BodyAllowance"/>, or the
        /// radius of a large body. Targets() still finds it, since its overlap test reaches the body's surface.</summary>
        public static float Pad(Health target) =>
            target.TryGetComponent<CapsuleCollider>(out var body) && body.radius > LargeBodyRadius ? body.radius : BodyAllowance;

        static List<Health> Targets(Vector3 center, float radius, int mask, Team attacker)
        {
            var result = new List<Health>();
            foreach (var c in Physics.OverlapSphere(center, radius, mask, QueryTriggerInteraction.Ignore))
            {
                var h = c.GetComponentInParent<Health>();
                if (h != null && !h.IsDead && h.team != attacker && !result.Contains(h)) result.Add(h);
            }
            return result;
        }

        /// <summary>Walls and cover block melee and blast damage (chest to chest), so hiding behind cover works.</summary>
        public static bool HasClearLine(Vector3 fromFeet, Vector3 toFeet)
        {
            Vector3 from = fromFeet + Vector3.up * ProjectileHeight;
            Vector3 to = toFeet + Vector3.up * 1f;
            return !Physics.Linecast(from, to, Layers.Mask(Layers.Obstacle), QueryTriggerInteraction.Ignore);
        }

        static void Hit(Health target, in AttackRequest r, float damage, float knockback, Vector3 pushDirection)
        {
            if (!HasClearLine(r.Origin, target.transform.position)) return;
            float dealt = target.ApplyDamage(new DamageInfo
            {
                Amount = damage,
                SourcePosition = r.Origin,
                Instigator = r.Instigator,
                Knockback = knockback,
            });
            if (dealt > 0f)
            {
                r.OnDamageDealt?.Invoke(target, dealt);
                if (r.HitVfxPrefab != null)
                {
                    Vector3 hitPos = target.transform.position + Vector3.up * 1f;
                    Quaternion rot = pushDirection.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(pushDirection) : Quaternion.identity;
                    var vfx = UnityEngine.Object.Instantiate(r.HitVfxPrefab, hitPos, rot);
                    if (vfx != null)
                    {
                        var pss = vfx.GetComponentsInChildren<ParticleSystem>();
                        for (int i = 0; i < pss.Length; i++)
                        {
                            if (!pss[i].isPlaying) pss[i].Play(true);
                        }
                        UnityEngine.Object.Destroy(vfx, 3f);
                    }
                }
            }
            if (knockback > 0f && target.TryGetComponent<IKnockbackReceiver>(out var receiver))
                receiver.ApplyKnockback(pushDirection, knockback);
            if (r.Stagger > 0f && dealt > 0f && target.TryGetComponent<IStaggerReceiver>(out var off)) off.Stagger(r.Stagger);
        }
    }
}
