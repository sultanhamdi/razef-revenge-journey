using System.Linq;
using Razef.Stats;
using UnityEditor;
using UnityEngine;

namespace Razef.Tests
{
    /// <summary>Factories for in-memory definitions and loaders for the real data assets.</summary>
    public static class TestData
    {
        public static WeaponDefinition W(float damage = 10f, float defense = 0f, float movePercent = 0f,
            float range = 1f, float attackCooldown = 1f, AttackType attackType = AttackType.MeleeArc)
        {
            var w = ScriptableObject.CreateInstance<WeaponDefinition>();
            w.id = "test";
            w.damage = damage;
            w.defense = defense;
            w.movePercent = movePercent;
            w.range = range;
            w.attackCooldown = attackCooldown;
            w.attackType = attackType;
            w.buffs = new BuffDefinition[0];
            return w;
        }

        public static BuffDefinition B(params StatModifier[] modifiers)
        {
            var b = ScriptableObject.CreateInstance<BuffDefinition>();
            b.id = "test_buff";
            b.modifiers = modifiers;
            return b;
        }

        public static StatModifier Mod(StatType stat, ModifierOp op, float value) =>
            new StatModifier { stat = stat, op = op, value = value };

        public static ComputedStats Compute(WeaponDefinition weapon, params BuffDefinition[] buffs) =>
            StatCalculator.Compute(weapon, buffs);

        public static WeaponDefinition LoadWeapon(string id) => Load<WeaponDefinition>(id, w => w.id);
        public static BuffDefinition LoadBuff(string id) => Load<BuffDefinition>(id, b => b.id);
        public static Razef.AI.EnemyDefinition LoadEnemy(string id) => Load<Razef.AI.EnemyDefinition>(id, e => e.id);
        public static Razef.Levels.LevelDefinition LoadLevel(int number) =>
            Load<Razef.Levels.LevelDefinition>(number.ToString(), l => l.levelNumber.ToString());

        public static Razef.Core.GameConfig LoadConfig()
        {
            var config = AssetDatabase.LoadAssetAtPath<Razef.Core.GameConfig>("Assets/_Game/Data/GameConfig.asset");
            Assert(config != null, "GameConfig not found");
            return config;
        }

        public static T Load<T>(string id, System.Func<T, string> idOf) where T : Object
        {
            var match = AssetDatabase.FindAssets("t:" + typeof(T).Name)
                .Select(guid => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(guid)))
                .FirstOrDefault(a => a != null && idOf(a) == id);
            Assert(match != null, $"{typeof(T).Name} '{id}' not found");
            return match;
        }

        static void Assert(bool condition, string message)
        {
            if (!condition) NUnit.Framework.Assert.Fail(message);
        }
    }
}
