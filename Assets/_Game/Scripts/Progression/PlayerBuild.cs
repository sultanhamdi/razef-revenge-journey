using System;
using System.Collections.Generic;
using System.Linq;
using Razef.Stats;

namespace Razef.Progression
{
    /// <summary>The player's current weapon and the buffs bought for it (design doc §3, §5.1).</summary>
    public sealed class PlayerBuild
    {
        readonly List<BuffDefinition> buffs = new List<BuffDefinition>();

        public WeaponDefinition Weapon { get; private set; }
        public IReadOnlyList<BuffDefinition> Buffs => buffs;
        public bool IsUnarmed => Weapon.isUnarmed;
        /// <summary>True once the player has held any real weapon (disqualifies the Bare-Hand Run).</summary>
        public bool EverArmed { get; private set; }
        public ComputedStats Stats { get; private set; }

        public event Action Changed;

        public PlayerBuild(WeaponDefinition fists)
        {
            Weapon = fists;
            Recompute();
        }

        /// <summary>Switching weapons discards every buff of the old weapon.</summary>
        public void Equip(WeaponDefinition weapon)
        {
            Weapon = weapon;
            buffs.Clear();
            EverArmed |= !weapon.isUnarmed;
            Recompute();
            Changed?.Invoke();
        }

        public void AddBuff(BuffDefinition buff)
        {
            if (Weapon.buffs == null || !Weapon.buffs.Contains(buff))
                throw new ArgumentException($"Buff '{buff.id}' does not belong to weapon '{Weapon.id}'.", nameof(buff));
            buffs.Add(buff);
            Recompute();
            Changed?.Invoke();
        }

        public void Apply(ChoiceOption option)
        {
            switch (option.Kind)
            {
                case ChoiceKind.NewWeapon: Equip(option.Weapon); break;
                case ChoiceKind.Buff: AddBuff(option.Buff); break;
            }
        }

        void Recompute() => Stats = StatCalculator.Compute(Weapon, buffs);
    }
}
