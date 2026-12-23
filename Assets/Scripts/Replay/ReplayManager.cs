using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace PenaltyShootout
{
    public class ReplayManager : MonoBehaviour
    {
        private struct ReplayFrame
        {
            public float time;
            public Vector3 ballPos;
            public Quaternion ballRot;
            public Vector3 shooterPos;
            public Quaternion shooterRot;
            public Vector3 gkPos;
            public Quaternion gkRot;
        }

        public Transform ball;
        public Transform shooter;
        public Transform goalkeeper;
        public CameraController cameraController;

        private readonly List<ReplayFrame> _frames = new List<ReplayFrame>();
        private bool _recording;
        private Coroutine _playRoutine;

        public bool IsPlaying { get; private set; }

        public void BeginRecording()
        {
            _frames.Clear();
            _recording = true;
        }

        public void EndRecording()
        {
            _recording = false;
        }

        private void FixedUpdate()
        {
            if (!_recording) return;
            _frames.Add(new ReplayFrame
            {
                time = Time.time,
                ballPos = ball.position,
                ballRot = ball.rotation,
                shooterPos = shooter.position,
                shooterRot = shooter.rotation,
                gkPos = goalkeeper.position,
                gkRot = goalkeeper.rotation
            });
        }

        public void Play(float speed, ReplayCameraAngle angle, System.Action onComplete)
        {
            if (_frames.Count < 2) { onComplete?.Invoke(); return; }
            if (_playRoutine != null) StopCoroutine(_playRoutine);
            _playRoutine = StartCoroutine(PlayRoutine(speed, angle, onComplete));
        }

        private IEnumerator PlayRoutine(float speed, ReplayCameraAngle angle, System.Action onComplete)
        {
            IsPlaying = true;
            cameraController.SetReplayAngle(angle);
            cameraController.SetPhase(CameraPhase.Replay);

            float startTime = _frames[0].time;
            float endTime = _frames[_frames.Count - 1].time;
            float duration = Mathf.Max(0.01f, endTime - startTime);
            float t = 0f;

            while (t < duration)
            {
                t += Time.deltaTime * speed;
                SampleAt(startTime + Mathf.Min(t, duration));
                yield return null;
            }

            SampleAt(endTime);
            IsPlaying = false;
            onComplete?.Invoke();
        }

        private void SampleAt(float sampleTime)
        {
            int index = 0;
            for (int i = 0; i < _frames.Count - 1; i++)
            {
                index = i;
                if (_frames[i + 1].time >= sampleTime) break;
            }

            ReplayFrame a = _frames[index];
            ReplayFrame b = _frames[Mathf.Min(index + 1, _frames.Count - 1)];
            float span = Mathf.Max(0.0001f, b.time - a.time);
            float u = Mathf.Clamp01((sampleTime - a.time) / span);

            ball.position = Vector3.Lerp(a.ballPos, b.ballPos, u);
            ball.rotation = Quaternion.Lerp(a.ballRot, b.ballRot, u);
            shooter.position = Vector3.Lerp(a.shooterPos, b.shooterPos, u);
            shooter.rotation = Quaternion.Lerp(a.shooterRot, b.shooterRot, u);
            goalkeeper.position = Vector3.Lerp(a.gkPos, b.gkPos, u);
            goalkeeper.rotation = Quaternion.Lerp(a.gkRot, b.gkRot, u);
        }

        public void SkipReplay()
        {
            if (_playRoutine != null)
            {
                StopCoroutine(_playRoutine);
                IsPlaying = false;
            }
        }
    }
}
