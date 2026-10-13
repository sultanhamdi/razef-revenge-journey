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

        /// <summary>How far the attack reaches; for radial attacks that is the AoE radius.</summary>
        public float Reach => AttackType == AttackType.Radial ? AoERadius : Range;
    }
}
