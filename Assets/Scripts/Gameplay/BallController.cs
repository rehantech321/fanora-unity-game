using System;
using System.Collections;
using UnityEngine;

namespace PenaltyShootout
{
    [RequireComponent(typeof(Rigidbody))]
    public class BallController : MonoBehaviour
    {
        public Rigidbody Rb { get; private set; }
        public Vector3 StartPosition { get; private set; }
        public Quaternion StartRotation { get; private set; }

        public AudioManager audioManager;

        [Header("Flight")]
        public float minSpeed = 14f;
        public float maxSpeed = 30f;
        public float arcBottom = 0.05f;
        public float arcMid = 0.25f;
        public float arcTop = 0.9f;
        public float sidespinForce = 2.5f;
        public float resolveTimeout = 3.5f;

        public event Action OnGoal;
        public event Action OnSaved;
        public event Action OnMiss;

        private bool _resolved;
        private bool _launched;
        private Vector3 _spinAxis;
        private Coroutine _timeoutRoutine;

        private void Awake()
        {
            Rb = GetComponent<Rigidbody>();
            StartPosition = transform.position;
            StartRotation = transform.rotation;
            Rb.isKinematic = true;
        }

        public void ResetBall()
        {
            StopAllCoroutines();
            _resolved = false;
            _launched = false;
            Rb.isKinematic = true;
            Rb.linearVelocity = Vector3.zero;
            Rb.angularVelocity = Vector3.zero;
            transform.position = StartPosition;
            transform.rotation = StartRotation;
        }

        public void Launch(Vector3 targetPoint, float power01, TargetArea area)
        {
            if (_launched) return;
            _launched = true;
            _resolved = false;
            Rb.isKinematic = false;

            Vector3 origin = transform.position;
            Vector3 delta = targetPoint - origin;
            float horizontalDist = new Vector2(delta.x, delta.z).magnitude;
            float speed = Mathf.Lerp(minSpeed, maxSpeed, power01);
            float time = Mathf.Max(0.3f, horizontalDist / speed);
            float g = Mathf.Abs(Physics.gravity.y);

            float arc = IsTopRow(area) ? arcTop : (IsMiddleRow(area) ? arcMid : arcBottom);

            Vector3 velocity = new Vector3(delta.x / time, 0f, delta.z / time);
            velocity.y = delta.y / time + 0.5f * g * time + arc;

            Rb.linearVelocity = velocity;
            _spinAxis = new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-0.3f, 0.3f), 0f).normalized;
            Rb.angularVelocity = _spinAxis * sidespinForce * power01 * 10f;

            _timeoutRoutine = StartCoroutine(TimeoutWatch());
        }

        private static bool IsTopRow(TargetArea a) => a == TargetArea.TopLeft || a == TargetArea.TopCenter || a == TargetArea.TopRight;
        private static bool IsMiddleRow(TargetArea a) => a == TargetArea.MiddleLeft || a == TargetArea.MiddleCenter || a == TargetArea.MiddleRight;

        private IEnumerator TimeoutWatch()
        {
            yield return new WaitForSeconds(resolveTimeout);
            if (!_resolved) Resolve(ShotResult.Miss);
        }

        private void FixedUpdate()
        {
            if (!_launched || _resolved) return;
            Vector3 magnus = Vector3.Cross(_spinAxis, Rb.linearVelocity) * 0.015f;
            Rb.AddForce(magnus, ForceMode.Acceleration);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision.collider.CompareTag("Ground"))
            {
                audioManager?.PlayBounce();
                return;
            }
            if (collision.collider.CompareTag("Post"))
            {
                audioManager?.PlayPostHit();
                return;
            }

            if (_resolved || !_launched) return;

            if (collision.collider.CompareTag("Goalkeeper"))
            {
                audioManager?.PlayGoalkeeperDive();
                Resolve(ShotResult.Saved);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (_resolved || !_launched) return;

            if (other.CompareTag("GoalLine"))
            {
                audioManager?.PlayNetRustle();
                Resolve(ShotResult.Goal);
            }
            else if (other.CompareTag("MissZone"))
            {
                Resolve(ShotResult.Miss);
            }
        }

        private void Resolve(ShotResult result)
        {
            if (_resolved) return;
            _resolved = true;
            if (_timeoutRoutine != null) StopCoroutine(_timeoutRoutine);

            switch (result)
            {
                case ShotResult.Goal: OnGoal?.Invoke(); break;
                case ShotResult.Saved: OnSaved?.Invoke(); break;
                case ShotResult.Miss: OnMiss?.Invoke(); break;
            }
        }
    }
}
