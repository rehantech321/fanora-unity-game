using System.Collections;
using UnityEngine;

namespace PenaltyShootout
{
    public class CameraController : MonoBehaviour
    {
        public Camera mainCamera;
        public Transform mainGameplayAnchor;
        public Transform goalkeeperAnchor;
        public Transform goalReactionAnchor;
        public Transform replayBehindAnchor;
        public Transform replaySideAnchor;
        public Transform replayGoalkeeperAnchor;

        public Transform ballFollowTarget;
        public Rigidbody ballRigidbody;
        public Vector3 ballFollowOffset = new Vector3(0, 1.6f, -4.5f);
        public float ballFollowSmoothTime = 0.12f;
        public float ballLookAheadTime = 0.18f;
        public float ballHeightFollowFactor = 0.6f;
        public float ballMaxHeightBoost = 2.5f;

        [Header("Main Menu Orbit")]
        public Transform menuOrbitPivot;
        public float menuOrbitRadius = 15f;
        public float menuOrbitHeight = 6.5f;
        public float menuOrbitSpeed = 5f;

        public float followLerp = 6f;
        public float transitionLerp = 4f;

        private CameraPhase _phase = CameraPhase.MainGameplay;
        private Transform _activeAnchor;
        private Coroutine _shakeRoutine;
        private Vector3 _shakeOffset;
        private Vector3 _ballFollowVelocity;

        private void Awake()
        {
            if (mainCamera == null) mainCamera = Camera.main;
            _activeAnchor = mainGameplayAnchor;
        }

        public void SetPhase(CameraPhase phase)
        {
            _phase = phase;
            switch (phase)
            {
                case CameraPhase.MainMenu: _activeAnchor = null; break;
                case CameraPhase.MainGameplay: _activeAnchor = mainGameplayAnchor; break;
                case CameraPhase.Goalkeeper: _activeAnchor = goalkeeperAnchor; break;
                case CameraPhase.GoalReaction: _activeAnchor = goalReactionAnchor; break;
                case CameraPhase.BallFollow: _activeAnchor = null; _ballFollowVelocity = Vector3.zero; break;
                case CameraPhase.Replay: _activeAnchor = replayBehindAnchor; break;
            }
        }

        public void SetReplayAngle(ReplayCameraAngle angle)
        {
            switch (angle)
            {
                case ReplayCameraAngle.BehindPlayer: _activeAnchor = replayBehindAnchor; break;
                case ReplayCameraAngle.Side: _activeAnchor = replaySideAnchor; break;
                case ReplayCameraAngle.Goalkeeper: _activeAnchor = replayGoalkeeperAnchor; break;
            }
        }

        private void LateUpdate()
        {
            if (mainCamera == null) return;

            if (_phase == CameraPhase.MainMenu && menuOrbitPivot != null)
            {
                float angle = Time.time * menuOrbitSpeed;
                Vector3 offset = Quaternion.Euler(0f, angle, 0f) * new Vector3(0f, 0f, -menuOrbitRadius);
                Vector3 targetPos = menuOrbitPivot.position + offset + Vector3.up * menuOrbitHeight;
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, targetPos, Time.deltaTime * 2f);
                Vector3 lookDir = menuOrbitPivot.position - mainCamera.transform.position;
                if (lookDir.sqrMagnitude > 0.0001f)
                {
                    mainCamera.transform.rotation = Quaternion.Lerp(mainCamera.transform.rotation,
                        Quaternion.LookRotation(lookDir.normalized), Time.deltaTime * 2f);
                }
            }
            else if (_phase == CameraPhase.BallFollow && ballFollowTarget != null)
            {
                Vector3 ballPos = ballFollowTarget.position;
                Vector3 ballVelocity = ballRigidbody != null ? ballRigidbody.linearVelocity : Vector3.zero;

                // Predicted point slightly ahead of the ball along its current flight,
                // so a fast shot is led rather than chased.
                Vector3 predicted = ballPos + ballVelocity * ballLookAheadTime;

                // Rise with the ball's height (capped) so lobbed/high shots stay framed
                // instead of climbing out of shot.
                float heightBoost = Mathf.Clamp(ballPos.y * ballHeightFollowFactor, 0f, ballMaxHeightBoost);
                Vector3 desiredPos = ballPos + ballFollowOffset + Vector3.up * heightBoost;

                mainCamera.transform.position = Vector3.SmoothDamp(
                    mainCamera.transform.position, desiredPos + _shakeOffset, ref _ballFollowVelocity, ballFollowSmoothTime);

                Vector3 lookTarget = Vector3.Lerp(ballPos, predicted, 0.4f);
                Vector3 lookDir = lookTarget - mainCamera.transform.position;
                if (lookDir.sqrMagnitude > 0.0001f)
                {
                    mainCamera.transform.rotation = Quaternion.Slerp(mainCamera.transform.rotation,
                        Quaternion.LookRotation(lookDir.normalized), Time.deltaTime * followLerp);
                }
            }
            else if (_activeAnchor != null)
            {
                mainCamera.transform.position = Vector3.Lerp(mainCamera.transform.position, _activeAnchor.position + _shakeOffset, Time.deltaTime * transitionLerp);
                mainCamera.transform.rotation = Quaternion.Lerp(mainCamera.transform.rotation, _activeAnchor.rotation, Time.deltaTime * transitionLerp);
            }
        }

        public void Shake(float intensity, float duration)
        {
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                float damp = 1f - (t / duration);
                _shakeOffset = UnityEngine.Random.insideUnitSphere * intensity * damp;
                yield return null;
            }
            _shakeOffset = Vector3.zero;
        }
    }
}
