using System.Collections.Generic;
using UnityEngine;

namespace Razef.Stats
{
    public static class PlayerBase
    {
        public const float MaxHP = 100f;
        public const float MoveSpeed = 5f;
    }

    public static class StatCalculator
    {
        public const float MinDefense = -1f;
        public const float MaxDefense = 0.75f;

        public static ComputedStats Compute(WeaponDefinition weapon, IReadOnlyList<BuffDefinition> buffs)
        {
            float Eval(StatType stat, float baseValue)
            {
                float value = baseValue;
                bool hasSet = false;
                float setValue = 0f;
                float product = 1f;
                if (buffs != null)
                {
                    foreach (var buff in buffs)
                    {
                        if (buff == null || buff.modifiers == null) continue;
                        foreach (var mod in buff.modifiers)
                        {
                            if (mod.stat != stat) continue;
                            switch (mod.op)
                            {
                                case ModifierOp.Add: value += mod.value; break;
                                case ModifierOp.Set: hasSet = true; setValue = mod.value; break;
                                case ModifierOp.Multiply: product *= mod.value; break;
                            }
                        }
                    }
                }
                if (hasSet) value = setValue;
                return value * product;
            }

            float movePercent = Eval(StatType.MovePercent, weapon.movePercent);
            float moveMultiplier = Eval(StatType.MoveMultiplier, 1f);

            return new ComputedStats
            {
                MaxHP = Eval(StatType.MaxHP, PlayerBase.MaxHP),
                Damage = Eval(StatType.Damage, weapon.damage),
                AttackCooldown = Eval(StatType.AttackCooldown, weapon.attackCooldown),
                Range = Eval(StatType.Range, weapon.range),
                MoveSpeed = PlayerBase.MoveSpeed * (1f + movePercent) * moveMultiplier,
                Defense = Mathf.Clamp(Eval(StatType.Defense, weapon.defense), MinDefense, MaxDefense),
                AoERadius = Eval(StatType.AoERadius, weapon.aoeRadius),
                CastDelay = Eval(StatType.CastDelay, weapon.castDelay),
                ProjectileCount = Mathf.Max(1, Mathf.RoundToInt(Eval(StatType.ProjectileCount, 1f))),
                Lifesteal = Eval(StatType.Lifesteal, 0f),
                Knockback = Eval(StatType.Knockback, weapon.knockback),
                HomingAngle = Eval(StatType.HomingAngle, 0f),
                ProjectileSpeed = weapon.projectileSpeed,
                ArcAngle = weapon.arcAngle,
                PierceWidth = weapon.pierceWidth,
                SpreadAngle = weapon.spreadAngle,
                AttackType = weapon.attackType,
            };
        }
    }

    public static class DamageMath
    {
        public static float DamageTaken(float incoming, float defense) =>
            incoming * (1f - Mathf.Clamp(defense, StatCalculator.MinDefense, StatCalculator.MaxDefense));
    }
}
