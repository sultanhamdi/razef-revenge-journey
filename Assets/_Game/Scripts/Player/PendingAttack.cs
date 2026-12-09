namespace Razef.Player
{
    /// <summary>How a windup ended.</summary>
    public enum WindupEnd
    {
        /// <summary>The hit lands.</summary>
        Fire,
        /// <summary>The hit is lost and nobody was told yet: raise AttackCancelled now.</summary>
        Cancelled,
        /// <summary>The hit is lost and AttackCancelled was already raised during the windup.</summary>
        AlreadyCancelled,
    }

    /// <summary>The attack between the click and its impact (spec 2026-12-06 §2, review fix 2026-12-08). A dodge, death or
    /// a different weapon during the windup drops the hit; <see cref="Cancel"/> says once when to announce it.</summary>
    public class PendingAttack
    {
        public bool Active { get; private set; }
        public bool Cancelled { get; private set; }

        int dodgesAtClick;
        object weaponAtClick;

        public void Begin(object weapon, int dodges)
        {
            Active = true;
            Cancelled = false;
            weaponAtClick = weapon;
            dodgesAtClick = dodges;
        }

        /// <summary>Drops the pending hit. True only the first time during an active windup (raise AttackCancelled then).</summary>
        public bool Cancel()
        {
            if (!Active || Cancelled) return false;
            Cancelled = true;
            return true;
        }

        /// <summary>The build changed. A different weapon drops the pending hit (true: announce it); a buff on the same
        /// weapon doesn't.</summary>
        public bool OnWeaponChanged(object weapon) => Active && !Equals(weapon, weaponAtClick) && Cancel();

        public WindupEnd End(bool dead, bool dodging, int dodgesNow, object weaponNow)
        {
            Active = false;
            if (Cancelled) return WindupEnd.AlreadyCancelled;
            bool lands = PlayerCombat.HitLands(dead, dodging, dodgesAtClick, dodgesNow) && Equals(weaponNow, weaponAtClick);
            return lands ? WindupEnd.Fire : WindupEnd.Cancelled;
        }

        /// <summary>The windup stopped without an end (component disabled).</summary>
        public void Reset()
        {
            Active = false;
            Cancelled = false;
            weaponAtClick = null;
        }
    }
}
