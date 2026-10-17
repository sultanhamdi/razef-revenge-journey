using System.Linq;
using Razef.Core;
using UnityEngine;

namespace Razef.UI
{
    /// <summary>Root of the GameUI prefab: wires every view to the GameManager and owns the <see cref="ModalStack"/>
    /// that decides when the game is paused. Esc (Player/Pause) goes only to the pause menu; the choice panel and the
    /// end screen ignore it.</summary>
    public class GameUI : MonoBehaviour
    {
        public HUDView hud;
        public ChoicePanelView choicePanel;
        public EndScreenView endScreen;
        public PauseMenuView pauseMenu;
        public InteractPromptView interactPrompt;

        GameManager game;

        public ModalStack Modals { get; } = new ModalStack();

        public void Bind(GameManager gm)
        {
            game = gm;
            Modals.PausedChanged += paused => Time.timeScale = paused ? 0f : 1f;
            hud.Bind(gm);
            interactPrompt.Bind(gm);
            choicePanel.Bind(Modals);
            endScreen.Bind(Modals);
            pauseMenu.Bind(Modals, () => choicePanel.IsOpen || endScreen.IsOpen, gm.Restart, gm.GoToMainMenu, PauseStatus);
            if (gm.Settings != null) pauseMenu.settings.Bind(gm.Settings);
            gm.ChoiceRequested += OnChoiceRequested;
            gm.RunEnded += OnRunEnded;
        }

        void OnDestroy()
        {
            if (game == null) return;
            game.ChoiceRequested -= OnChoiceRequested;
            game.RunEnded -= OnRunEnded;
        }

        void Update()
        {
            if (game != null && game.Player != null && game.Player.Input.PausePressed) pauseMenu.HandleEscape();
        }

        string PauseStatus() =>
            RunText.PauseStatus(game.Flow.LevelIndex, Razef.Localization.Loc.WeaponName(game.Build.Weapon),
                game.Build.Buffs.Select(Razef.Localization.Loc.BuffName).ToArray(), game.PlayTime);

        void OnChoiceRequested(ChoiceRequest request) => choicePanel.Show(request, game.Build, game.SubmitChoice);

        void OnRunEnded(RunSummary summary) => endScreen.Show(summary, game.Restart, game.GoToMainMenu, game.Flow.LevelIndex);
    }
}
