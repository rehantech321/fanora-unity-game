using UnityEngine;
using UnityEngine.UI;

namespace PenaltyShootout
{
    public class UIManager : MonoBehaviour
    {
        [Header("Panels")]
        public GameObject mainMenuPanel;
        public GameObject howToPlayPanel;
        public GameObject settingsPanel;
        public GameObject hudPanel;
        public GameObject resultPanel;
        public GameObject finalResultsPanel;
        public GameObject pausePanel;

        [Header("HUD")]
        public Text penaltyCounterText;
        public Text scoreText;
        public Text selectedTargetText;
        public Image[] penaltyPips;
        public Color pipPending = Color.gray;
        public Color pipGoal = Color.green;
        public Color pipSaved = Color.red;
        public Color pipMiss = Color.yellow;
        public Slider powerSlider;

        [Header("Result")]
        public Text resultText;

        [Header("Final Results")]
        public Text finalGoalsText;
        public Text finalSavesText;
        public Text finalMissesText;
        public Text finalVerdictText;

        public GameManager gameManager;
        public ScoreManager scoreManager;

        private void Start()
        {
            if (scoreManager != null)
            {
                scoreManager.OnScoreChanged += RefreshHud;
            }
            RefreshHud();
        }

        public void OnGameStateChanged(GameState state)
        {
            SetActive(mainMenuPanel, state == GameState.MainMenu);
            SetActive(howToPlayPanel, state == GameState.HowToPlay);
            SetActive(settingsPanel, state == GameState.Settings);
            SetActive(hudPanel, state == GameState.Aiming || state == GameState.Shooting);
            SetActive(resultPanel, state == GameState.Result);
            SetActive(finalResultsPanel, state == GameState.FinalResults);
            SetActive(pausePanel, state == GameState.Paused);
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null) go.SetActive(active);
        }

        public void RefreshHud()
        {
            if (scoreManager == null) return;
            if (penaltyCounterText != null)
                penaltyCounterText.text = "Penalty " + Mathf.Min(scoreManager.CurrentPenaltyNumber, ScoreManager.MaxPenalties) + "/" + ScoreManager.MaxPenalties;
            if (scoreText != null)
                scoreText.text = "Score " + scoreManager.TotalGoals;

            for (int i = 0; i < penaltyPips.Length; i++)
            {
                if (penaltyPips[i] == null) continue;
                if (i < scoreManager.History.Count)
                {
                    var r = scoreManager.History[i];
                    penaltyPips[i].color = r == ShotResult.Goal ? pipGoal : (r == ShotResult.Saved ? pipSaved : pipMiss);
                }
                else
                {
                    penaltyPips[i].color = pipPending;
                }
            }
        }

        public void SetSelectedTarget(TargetArea area)
        {
            if (selectedTargetText != null) selectedTargetText.text = "Target: " + SplitCamel(area.ToString());
        }

        public void SetPower(float power01)
        {
            if (powerSlider != null) powerSlider.value = power01;
        }

        public void ShowResult(ShotResult result)
        {
            if (resultText == null) return;
            if (result == ShotResult.Goal)
            {
                resultText.text = "GOAL!";
                resultText.color = pipGoal;
            }
            else if (result == ShotResult.Saved)
            {
                resultText.text = "SAVED!";
                resultText.color = pipSaved;
            }
            else
            {
                resultText.text = "MISS!";
                resultText.color = pipMiss;
            }
        }

        public void ShowFinalResults(ScoreManager sm)
        {
            if (finalGoalsText != null) finalGoalsText.text = "Goals: " + sm.TotalGoals;
            if (finalSavesText != null) finalSavesText.text = "Saved: " + sm.TotalSaves;
            if (finalMissesText != null) finalMissesText.text = "Missed: " + sm.TotalMisses;
            if (finalVerdictText != null) finalVerdictText.text = sm.GetMatchResultLabel();
        }

        private static string SplitCamel(string value)
        {
            return System.Text.RegularExpressions.Regex.Replace(value, "(\\B[A-Z])", " $1");
        }
    }
}
