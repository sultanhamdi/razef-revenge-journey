using UnityEngine;
using UnityEngine.SceneManagement;

namespace Razef.UI
{
    /// <summary>Scene changes (MainMenu = build index 0, Game = 1). Always unpauses first, so leaving a paused game
    /// never leaves the next scene frozen.</summary>
    public static class SceneFlow
    {
        public const string MainMenu = "MainMenu";
        public const string Game = "Game";

        public static void LoadMainMenu() => Load(MainMenu);

        public static void LoadGame() => Load(Game);

        static void Load(string scene)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(scene);
        }
    }
}
