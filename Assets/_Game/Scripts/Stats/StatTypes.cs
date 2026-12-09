using System;

namespace Razef.Stats
{
    public enum StatType
    {
        MaxHP,
        Damage,
        AttackCooldown,
        Range,
        MovePercent,
        MoveMultiplier,
        Defense,
        AoERadius,
        CastDelay,
        ProjectileCount,
        Lifesteal,
        Knockback,
        HomingAngle,
    }

    /// <summary>Per stat: all Add, then the last Set, then the product of all Multiply. A repeated buff is weaker
    /// (<see cref="StatCalculator.RepeatStrength"/>).</summary>
    public enum ModifierOp
    {
        Add,
        Set,
        Multiply,
    }

    [Serializable]
    public struct StatModifier
    {
        public StatType stat;
        public ModifierOp op;
        public float value;
    }

    public enum AttackType
    {
        MeleeArc,
        Pierce,
        Radial,
        Projectile,
        MagicProjectile,
    }
}
