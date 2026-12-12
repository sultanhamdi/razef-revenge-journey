namespace Razef.Stats
{
    /// <summary>Final player stats for one weapon + buff combination.</summary>
    public sealed class ComputedStats
    {
        public float MaxHP { get; internal set; }
        public float Damage { get; internal set; }
        public float AttackCooldown { get; internal set; }
        public float Range { get; internal set; }
        public float MoveSpeed { get; internal set; }
        public float Defense { get; internal set; }
        public float AoERadius { get; internal set; }
        public float CastDelay { get; internal set; }
        public int ProjectileCount { get; internal set; }
        public float Lifesteal { get; internal set; }
        public float Knockback { get; internal set; }
        public float HomingAngle { get; internal set; }
        public float ProjectileSpeed { get; internal set; }
        public float ArcAngle { get; internal set; }
        public float PierceWidth { get; internal set; }
        public float SpreadAngle { get; internal set; }
        public AttackType AttackType { get; internal set; }

        public bool IsMelee => AttackType == AttackType.MeleeArc || AttackType == AttackType.Pierce || AttackType == AttackType.Radial;

        /// <summary>How far the attack reaches, as the AI reads it: the AoE radius for radial attacks, the range for
        /// melee, and <see cref="ProjectileThreatReach"/> for the bow and staff, whose shots fly 200 m (spec 2026-12-11 §1.1).</summary>
        public float Reach => AttackType switch
        {
            AttackType.Radial => AoERadius,
            AttackType.Projectile or AttackType.MagicProjectile => ProjectileThreatReach,
            _ => Range,
        };

        /// <summary>The bow's GDD range: how far the AI treats a ranged player as dangerous.</summary>
        public const float ProjectileThreatReach = 15f;

        /// <summary>A copy for one attack (spec 2026-12-11, 2026-12-12): damage, projectile speed and area scaled,
        /// knockback added. The build's own stats stay untouched.</summary>
        public ComputedStats Scaled(float damageScale, float speedScale, float knockbackAdd, float areaScale = 1f)
        {
            var copy = (ComputedStats)MemberwiseClone();
            copy.Damage = Damage * damageScale;
            copy.ProjectileSpeed = ProjectileSpeed * speedScale;
            copy.Knockback = Knockback + knockbackAdd;
            copy.AoERadius = AoERadius * areaScale;
            return copy;
        }
    }
}
