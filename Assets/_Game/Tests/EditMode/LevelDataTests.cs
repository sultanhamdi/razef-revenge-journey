using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Razef.Levels;
using static Razef.Tests.TestData;

namespace Razef.Tests
{
    public class LevelDataTests
    {
        static Dictionary<string, int> Composition(LevelDefinition level) =>
            level.enemies.ToDictionary(e => e.enemy.id, e => e.count);

        [Test]
        public void Levels_MatchGdd()
        {
            CollectionAssert.IsEmpty(LoadLevel(0).enemies);
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["vanguard"] = 3 }, Composition(LoadLevel(1)));
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["vanguard"] = 2, ["shooter"] = 1 }, Composition(LoadLevel(2)));
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["vanguard"] = 1, ["shooter"] = 3 }, Composition(LoadLevel(3)));
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["vanguard"] = 2, ["shooter"] = 1, ["flanker"] = 2 }, Composition(LoadLevel(4)));
            CollectionAssert.AreEquivalent(new Dictionary<string, int> { ["vanguard_elite"] = 2, ["shooter"] = 2, ["flanker"] = 1 }, Composition(LoadLevel(5)));
        }

        [Test]
        public void EveryLevel_HasAtMostFiveEnemies()
        {
            for (int n = 0; n <= 6; n++) Assert.LessOrEqual(LoadLevel(n).TotalEnemies, 5, $"level {n}");
        }

        [Test]
        public void GameConfig_IsComplete()
        {
            var config = LoadConfig();
            Assert.AreEqual(7, config.levels.Length, "Safe Room, Levels 1–5 (GDD) and the Level 6 boss");
            for (int i = 0; i < config.levels.Length; i++) Assert.AreEqual(i, config.levels[i].levelNumber);
            Assert.AreEqual(5, config.armedWeapons.Length);
            Assert.IsTrue(config.armedWeapons.All(w => w != null && !w.isUnarmed));
            Assert.IsTrue(config.fists.isUnarmed);
            Assert.AreEqual(0.3f, config.clearHealPercent, 1e-4f);
        }
    }
}
