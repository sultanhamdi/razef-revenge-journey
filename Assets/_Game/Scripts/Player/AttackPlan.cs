namespace Razef.Player
{
    /// <summary>The attack being thrown (spec 2026-12-11): set by <see cref="PlayerCombat"/> before it raises
    /// <c>AttackStarted</c>, so the animator, trails and arm poses time it from here, not from the weapon alone.</summary>
    public struct AttackPlan
    {
        /// <summary>Seconds from the click to the hit (0: at once, like a released arrow).</summary>
        public float Windup;
        /// <summary>The player's attack clip (0 slash, 1 thrust, 2 slam).</summary>
        public int Animation;
        /// <summary>The combo's hit (1..3, sword and fists), 0 for other weapons.</summary>
        public int ComboStep;
        public float DamageScale;
        public float SpeedScale;
        public float KnockbackAdd;
        /// <summary>Multiplies the area of effect (a charged hammer slam).</summary>
        public float AreaScale;
        /// <summary>Multiplies the attack cooldown (the fists' flurry).</summary>
        public float CooldownScale;
        /// <summary>Seconds the hit enemies are staggered (the fists' third hit), 0 for none.</summary>
        public float Stagger;
        /// <summary>Released from a charge: the clip already waits with the weapon raised.</summary>
        public bool Charged;
        /// <summary>Multiplies the weapon's hit-stop and camera shake (a finisher or a charged slam weighs more).</summary>
        public float HitStopScale;

        public bool Scales => DamageScale != 1f || SpeedScale != 1f || KnockbackAdd != 0f || AreaScale != 1f;

        public static AttackPlan Plain(float windup, int animation) => new AttackPlan
        {
            Windup = windup, Animation = animation, DamageScale = 1f, SpeedScale = 1f, AreaScale = 1f,
            CooldownScale = 1f, HitStopScale = 1f,
        };
    }
}
