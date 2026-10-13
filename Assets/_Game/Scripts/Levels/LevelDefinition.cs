using System;
using System.Linq;
using Razef.AI;
using UnityEngine;

namespace Razef.Levels
{
    [Serializable]
    public struct EnemyEntry
    {
        public EnemyDefinition enemy;
        public int count;
    }

    [CreateAssetMenu(menuName = "Razef/Level Definition", fileName = "Level_")]
    public class LevelDefinition : ScriptableObject
    {
        [Tooltip("0 = Safe Room, 1..5 = combat levels.")]
        public int levelNumber;
        public string displayName;
        public GameObject prefab;
        public EnemyEntry[] enemies = new EnemyEntry[0];

        public int TotalEnemies => enemies == null ? 0 : enemies.Sum(e => e.count);
    }
}
