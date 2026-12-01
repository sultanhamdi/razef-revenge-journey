using Razef.Levels;
using Razef.PCG;
using Razef.Stats;
using UnityEngine;

namespace Razef.Core
{
    [CreateAssetMenu(menuName = "Razef/Game Config", fileName = "GameConfig")]
    public class GameConfig : ScriptableObject
    {
        [Tooltip("Index = level number: 0 Safe Room, 1..5 combat levels.")]
        public LevelDefinition[] levels = new LevelDefinition[0];
        public WeaponDefinition fists;
        public WeaponDefinition[] armedWeapons = new WeaponDefinition[0];
        public GameObject playerPrefab;
        public GameObject uiPrefab;
        public DungeonTheme dungeonTheme;
        [Tooltip("Fraction of Max HP healed when a level is cleared.")]
        public float clearHealPercent = 0.3f;
        [Tooltip("Dynamic Difficulty Adjustment (design doc §7.5).")]
        public Razef.AI.DifficultyTuning difficulty = new Razef.AI.DifficultyTuning();
        [Tooltip("Squad Tactician (design doc §7.6).")]
        public Razef.AI.SquadTuning squad = new Razef.AI.SquadTuning();
    }
}
