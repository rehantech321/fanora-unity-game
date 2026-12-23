using UnityEngine;
using UnityEngine.UI;

namespace PenaltyShootout
{
    // Wires every menu/HUD button to the right manager call at runtime, so the
    // scene stays correct even though SceneBuilder only assigns references
    // (no editor-time persistent listeners to go stale).
    public class MenuController : MonoBehaviour
    {
        public GameManager gameManager;
        public PenaltyManager penaltyManager;

        [Header("Main Menu")]
        public Button playButton;
        public Button howToPlayButton;
        public Button settingsButton;
        public Button exitButton;

        [Header("How To Play / Settings")]
        public Button backFromHowToPlayButton;
        public Button backFromSettingsButton;

        [Header("Pause")]
        public Button pauseButton;
        public Button resumeButton;
        public Button restartButton;
        public Button mainMenuFromPauseButton;

        [Header("Result")]
        public Button replayButton;
        public Button continueButton;

        [Header("Final Results")]
        public Button playAgainButton;
        public Button mainMenuFromFinalButton;

        private void Awake()
        {
            Bind(playButton, () => gameManager.StartNewGame());
            Bind(howToPlayButton, () => gameManager.ShowHowToPlay());
            Bind(settingsButton, () => gameManager.ShowSettings());
            Bind(exitButton, () => gameManager.QuitGame());

            Bind(backFromHowToPlayButton, () => gameManager.ReturnToMainMenu());
            Bind(backFromSettingsButton, () => gameManager.ReturnToMainMenu());

            Bind(pauseButton, () => gameManager.PauseGame());
            Bind(resumeButton, () => gameManager.ResumeGame());
            Bind(restartButton, () => gameManager.RestartMatch());
            Bind(mainMenuFromPauseButton, () => gameManager.ReturnToMainMenu());

            Bind(replayButton, () => penaltyManager.RequestReplay(0.6f, ReplayCameraAngle.BehindPlayer));
            Bind(continueButton, () => penaltyManager.ContinueAfterResult());

            Bind(playAgainButton, () => gameManager.StartNewGame());
            Bind(mainMenuFromFinalButton, () => gameManager.ReturnToMainMenu());
        }

        private static void Bind(Button button, UnityEngine.Events.UnityAction action)
        {
            if (button != null) button.onClick.AddListener(action);
        }
    }
}
