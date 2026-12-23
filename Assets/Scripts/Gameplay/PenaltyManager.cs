using System.Collections;
using UnityEngine;

namespace PenaltyShootout
{
    public class PenaltyManager : MonoBehaviour
    {
        public GameManager gameManager;
        public ScoreManager scoreManager;
        public UIManager uiManager;
        public AudioManager audioManager;
        public CameraController cameraController;
        public ReplayManager replayManager;
        public SettingsManager settingsManager;

        public ShooterController shooter;
        public GoalkeeperAI goalkeeper;
        public BallController ball;
        public TargetSelection targetSelection;
        public PowerMeter powerMeter;

        private TargetArea _selectedArea;
        private Vector3 _selectedPoint;
        private bool _attemptInProgress;

        private void Awake()
        {
            targetSelection.OnTargetChosen += HandleTargetChosen;
            powerMeter.OnPowerConfirmed += HandlePowerConfirmed;
            ball.OnGoal += () => HandleBallResolved(ShotResult.Goal);
            ball.OnSaved += () => HandleBallResolved(ShotResult.Saved);
            ball.OnMiss += () => HandleBallResolved(ShotResult.Miss);
        }

        public void BeginMatch()
        {
            StopAllCoroutines();
            BeginAttempt();
        }

        public void AbortMatch()
        {
            StopAllCoroutines();
            _attemptInProgress = false;
        }

        private void BeginAttempt()
        {
            shooter.ResetToStart();
            goalkeeper.ResetToReady();
            ball.ResetBall();
            targetSelection.ResetSelection();
            targetSelection.SetInteractable(true);
            powerMeter.ResetMeter();

            cameraController.SetPhase(CameraPhase.MainGameplay);
            gameManager.SetState(GameState.Aiming);
            _attemptInProgress = false;
        }

        private void HandleTargetChosen(TargetArea area, Vector3 point)
        {
            _selectedArea = area;
            _selectedPoint = point;
            uiManager.SetSelectedTarget(area);
            targetSelection.SetInteractable(false);
        }

        private void HandlePowerConfirmed(float power01)
        {
            if (_attemptInProgress || !targetSelection.HasSelection) return;
            uiManager.SetPower(power01);
            StartCoroutine(ExecuteShot(power01));
        }

        private IEnumerator ExecuteShot(float power01)
        {
            _attemptInProgress = true;
            gameManager.SetState(GameState.Shooting);
            replayManager.BeginRecording();
            cameraController.SetPhase(CameraPhase.MainGameplay);
            audioManager.PlayWhistle();

            bool kicked = false;
            shooter.RunAndKick(
                onKick: () =>
                {
                    kicked = true;
                    ball.Launch(_selectedPoint, power01, _selectedArea);
                    goalkeeper.ReactToShot(_selectedArea, power01, settingsManager.CurrentDifficulty);
                    audioManager.PlayKick();
                    cameraController.ballFollowTarget = ball.transform;
                    cameraController.ballRigidbody = ball.Rb;
                    cameraController.SetPhase(CameraPhase.BallFollow);
                    if (power01 > 0.75f) cameraController.Shake(0.08f, 0.2f);
                },
                onComplete: null);

            yield return new WaitUntil(() => kicked);
        }

        private void HandleBallResolved(ShotResult result)
        {
            if (!_attemptInProgress) return;
            _attemptInProgress = false;
            StartCoroutine(ResolveSequence(result));
        }

        private IEnumerator ResolveSequence(ShotResult result)
        {
            cameraController.SetPhase(CameraPhase.GoalReaction);
            yield return new WaitForSeconds(0.5f);

            replayManager.EndRecording();
            shooter.PlayResultAnimation(result);
            scoreManager.RecordResult(result);
            uiManager.ShowResult(result);
            audioManager.PlayCrowdReaction(result);
            gameManager.SetState(GameState.Result);
        }

        public void RequestReplay(float speed, ReplayCameraAngle angle)
        {
            ball.Rb.isKinematic = true;
            replayManager.Play(speed, angle, () =>
            {
                ball.Rb.isKinematic = false;
            });
        }

        public void SkipReplay()
        {
            replayManager.SkipReplay();
            ball.Rb.isKinematic = false;
        }

        public void ContinueAfterResult()
        {
            if (scoreManager.IsMatchComplete)
            {
                uiManager.ShowFinalResults(scoreManager);
                gameManager.SetState(GameState.FinalResults);
            }
            else
            {
                BeginAttempt();
            }
        }
    }
}
