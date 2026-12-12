namespace Razef.Player
{
    /// <summary>The spear's lunge (spec 2026-12-12 ciri khas §3): a fresh Attack press during a dodge, or just after it,
    /// turns the next thrust into a dash. Attack held since before the dodge stays a normal thrust.</summary>
    public class SpearLunge
    {
        public const string WeaponId = "spear";
        /// <summary>Seconds after the dodge in which a press still lunges (and a queued one waits for the cooldown).</summary>
        public const float Window = 0.2f;
        public const float Distance = 2.5f, Windup = 0.16f, Damage = 1.5f, Knockback = 3f, HitStop = 1.5f;

        float sinceDodge = float.PositiveInfinity;

        /// <summary>A press is waiting for the dodge to end.</summary>
        public bool Queued { get; private set; }

        /// <summary>Call once per frame; true when the lunge goes now.</summary>
        public bool Tick(float dt, bool dodging, bool pressed, bool canAttack)
        {
            if (dodging)
            {
                sinceDodge = 0f;
                Queued |= pressed;
                return false;
            }
            sinceDodge += dt;
            if (sinceDodge > Window)
            {
                Queued = false;
                return false;
            }
            Queued |= pressed;
            if (!Queued || !canAttack) return false;
            Reset();
            return true;
        }

        public void Reset()
        {
            Queued = false;
            sinceDodge = float.PositiveInfinity;
        }

        public static AttackPlan Plan(int animation)
        {
            var plan = AttackPlan.Plain(Windup, animation);
            plan.DamageScale = Damage;
            plan.KnockbackAdd = Knockback;
            plan.HitStopScale = HitStop;
            return plan;
        }
    }
}
