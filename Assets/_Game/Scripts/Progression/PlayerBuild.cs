using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Stats;

namespace Razef.Progression
{
    /// <summary>The weapon in hand, the one in reserve, and the buffs bought for each (design doc §3, §5.1; spec
    /// 2026-12-09 slot senjata). Stats always come from the weapon in hand.</summary>
    public sealed class PlayerBuild
    {
        sealed class Loadout
        {
            public WeaponDefinition Weapon;
            public readonly List<BuffDefinition> Buffs = new List<BuffDefinition>();
        }

        Loadout held;
        Loadout reserve;

        public WeaponDefinition Weapon => held.Weapon;
        public IReadOnlyList<BuffDefinition> Buffs => held.Buffs;
        public bool IsUnarmed => Weapon.isUnarmed;
        /// <summary>True once the player has held any real weapon (disqualifies the Bare-Hand Run).</summary>
        public bool EverArmed { get; private set; }
        public ComputedStats Stats { get; private set; }

        /// <summary>The weapon kept for a swap (Q / RB), or null.</summary>
        public WeaponDefinition ReserveWeapon => reserve?.Weapon;
        public IReadOnlyList<BuffDefinition> ReserveBuffs => reserve != null ? (IReadOnlyList<BuffDefinition>)reserve.Buffs : Array.Empty<BuffDefinition>();
        public bool HasReserve => reserve != null;

        public event Action Changed;

        public PlayerBuild(WeaponDefinition fists)
        {
            held = new Loadout { Weapon = fists };
            Recompute();
        }

        /// <summary>Takes a new weapon in hand. An armed hand's weapon (with its buffs) moves to the reserve, dropping
        /// the old reserve; fists are never stored. The weapon already held changes nothing; the reserve weapon swaps.</summary>
        public void Equip(WeaponDefinition weapon)
        {
            if (weapon == null || weapon == Weapon) return;
            if (reserve != null && weapon == reserve.Weapon)
            {
                Swap();
                return;
            }
            if (!IsUnarmed && !weapon.isUnarmed) reserve = held;
            held = new Loadout { Weapon = weapon };
            EverArmed |= !weapon.isUnarmed;
            Recompute();
            Changed?.Invoke();
        }

        /// <summary>Exchanges the weapon in hand with the reserve. False (and nothing changes) without a reserve.</summary>
        public bool Swap()
        {
            if (reserve == null) return false;
            (held, reserve) = (reserve, held);
            Recompute();
            Changed?.Invoke();
            return true;
        }

        public void AddBuff(BuffDefinition buff)
        {
            if (Weapon.buffs == null || !Weapon.buffs.Contains(buff))
                throw new ArgumentException($"Buff '{buff.id}' does not belong to weapon '{Weapon.id}'.", nameof(buff));
            held.Buffs.Add(buff);
            Recompute();
            Changed?.Invoke();
        }

        /// <summary>How many times the weapon in hand already has <paramref name="buff"/> (its next copy is weaker).</summary>
        public int TimesOwned(BuffDefinition buff) => held.Buffs.Count(b => b == buff);

        public void Apply(ChoiceOption option)
        {
            switch (option.Kind)
            {
                case ChoiceKind.NewWeapon: Equip(option.Weapon); break;
                case ChoiceKind.Buff: AddBuff(option.Buff); break;
            }
        }

        void Recompute() => Stats = StatCalculator.Compute(Weapon, held.Buffs);
    }
}
