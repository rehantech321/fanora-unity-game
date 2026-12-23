using System;
using UnityEngine;

namespace PenaltyShootout
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Managers")]
        public ScoreManager scoreManager;
        public PenaltyManager penaltyManager;
        public UIManager uiManager;
        public AudioManager audioManager;
        public SettingsManager settingsManager;
        public ReplayManager replayManager;
        public CameraController cameraController;

        public GameState CurrentState { get; private set; } = GameState.MainMenu;
        public event Action<GameState> OnStateChanged;

        private GameState _stateBeforePause;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            SetState(GameState.MainMenu);
        }

        public void SetState(GameState state)
        {
            CurrentState = state;
            OnStateChanged?.Invoke(state);
            if (uiManager != null) uiManager.OnGameStateChanged(state);

            // Gameplay camera phases (Aiming/Shooting/BallFollow/Result/...) are
            // driven directly by PenaltyManager during a match; here we only own
            // the cinematic stadium establishing shot used outside a match.
            if (cameraController != null &&
                (state == GameState.MainMenu || state == GameState.HowToPlay ||
                 state == GameState.Settings || state == GameState.FinalResults))
            {
                cameraController.SetPhase(CameraPhase.MainMenu);
            }
        }

        public void StartNewGame()
        {
            scoreManager.ResetMatch();
            SetState(GameState.Aiming);
            penaltyManager.BeginMatch();
        }

        public void ShowHowToPlay() => SetState(GameState.HowToPlay);

        public void ShowSettings() => SetState(GameState.Settings);

        public void ReturnToMainMenu()
        {
            Time.timeScale = 1f;
            penaltyManager.AbortMatch();
            SetState(GameState.MainMenu);
        }

        public void PauseGame()
        {
            if (CurrentState == GameState.Paused) return;
            _stateBeforePause = CurrentState;
            Time.timeScale = 0f;
            SetState(GameState.Paused);
        }

        public void ResumeGame()
        {
            Time.timeScale = 1f;
            SetState(_stateBeforePause);
        }

        public void RestartMatch()
        {
            Time.timeScale = 1f;
            StartNewGame();
        }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
