namespace Razef.Player
{
    /// <summary>The fists' flurry (spec 2026-12-12 ciri khas §5): two quick punches, then a slower blow that staggers.
    /// Counts its hits with <see cref="SwordCombo"/>; three cooldowns still add up to three GDD ones, so the DPS is the
    /// GDD's 25.</summary>
    public static class FistCombo
    {
        public const string WeaponId = "fists";
        public const float QuickCooldown = 0.75f, FinisherCooldown = 1.5f;
        public const float FinisherWindup = 0.2f, FinisherKnockback = 2f, FinisherHitStop = 2f, StaggerSeconds = 0.5f;

        /// <summary><paramref name="punch"/> as hit <paramref name="step"/> (1..3) of the flurry.</summary>
        public static AttackPlan Plan(AttackPlan punch, int step)
        {
            punch.ComboStep = step;
            punch.Animation = step - 1; // swing, straight, overhead
            punch.CooldownScale = step == SwordCombo.Finisher ? FinisherCooldown : QuickCooldown;
            if (step != SwordCombo.Finisher) return punch;
            punch.Windup = FinisherWindup;
            punch.KnockbackAdd = FinisherKnockback;
            punch.HitStopScale = FinisherHitStop;
            punch.Stagger = StaggerSeconds;
            return punch;
        }
    }
}
