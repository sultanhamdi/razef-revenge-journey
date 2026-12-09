using System.Collections.Generic;
using System.Linq;
using Razef.Stats;

namespace Razef.Progression
{
    /// <summary>Builds the options shown by the Safe Room altar and every MathGate (design doc §5.1).</summary>
    public static class ChoiceGenerator
    {
        /// <summary>Three random weapons plus "keep unarmed", so opening the altar never locks out the bare-hand run.</summary>
        public static List<ChoiceOption> ForSafeRoom(IReadOnlyList<WeaponDefinition> armed, System.Random rng)
        {
            var options = Pick(armed, 3, rng).Select(w => new ChoiceOption(w)).ToList();
            options.Add(new ChoiceOption(ChoiceKind.KeepUnarmed));
            return options;
        }

        public static List<ChoiceOption> ForMathGate(PlayerBuild build, IReadOnlyList<WeaponDefinition> armed, System.Random rng)
        {
            if (build.IsUnarmed)
            {
                var unarmed = Pick(armed, 4, rng).Select(w => new ChoiceOption(w)).ToList();
                unarmed.Add(new ChoiceOption(ChoiceKind.KeepUnarmed));
                return unarmed;
            }

            var others = armed.Where(w => w != build.Weapon && w != build.ReserveWeapon).ToList(); // never one already carried
            var eligibleBuffs = build.Weapon.buffs
                .Where(b => !(b.isUniqueEffect && build.Buffs.Contains(b)))
                .ToList();

            var options = Pick(others, 2, rng).Select(w => new ChoiceOption(w)).ToList();
            options.AddRange(Pick(eligibleBuffs, 2, rng).Select(b => new ChoiceOption(b)));
            return options;
        }

        /// <summary>Stats the player would have after taking <paramref name="option"/>; the build is not changed.</summary>
        public static ComputedStats Preview(PlayerBuild build, ChoiceOption option) => option.Kind switch
        {
            ChoiceKind.NewWeapon => StatCalculator.Compute(option.Weapon, new BuffDefinition[0]),
            ChoiceKind.Buff => StatCalculator.Compute(build.Weapon, build.Buffs.Append(option.Buff).ToList()),
            _ => build.Stats,
        };

        static List<T> Pick<T>(IReadOnlyList<T> source, int count, System.Random rng)
        {
            var pool = source.ToList();
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            return pool.Take(count).ToList();
        }
    }
}
