using Razef.Core;
using Razef.Player;
using Razef.Progression;
using UnityEngine;

namespace Razef.DebugTools
{
    /// <summary>Dev scene driver: loads one level with its squad around an unarmed player, without the game flow.</summary>
    public class AISandbox : MonoBehaviour
    {
        public GameConfig config;
        public int levelNumber = 1;
        public LevelManager levelManager;

        public PlayerCombat Player { get; private set; }
        public PlayerBuild Build { get; private set; }

        void Start()
        {
            Player = FindAnyObjectByType<PlayerCombat>();
            Build = new PlayerBuild(config.fists);
            Player.Initialize(Build);
            Load(levelNumber);
        }

        void Update()
        {
            if (Player != null && Player.Input.ToggleDebugPressed) AIDebugMode.Toggle();
        }

        public void Load(int number)
        {
            levelNumber = number;
            levelManager.Load(config.levels[number], Player);
            var follow = FindAnyObjectByType<CameraFollow>();
            if (follow != null) { follow.target = Player.transform; follow.SnapToTarget(); }
        }
    }
}
