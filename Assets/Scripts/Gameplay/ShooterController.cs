using System;
using System.Collections;
using UnityEngine;

namespace PenaltyShootout
{
    public class ShooterController : MonoBehaviour
    {
        public Animator animator;
        public Transform idleStartPoint;
        public Transform ballRestPoint;
        public float runDuration = 1.1f;
        public float kickDelay = 0.25f;
        public float followThroughDuration = 0.4f;
        public AnimationCurve runEase = AnimationCurve.EaseInOut(0, 0, 1, 1);

        private static readonly int RunHash = Animator.StringToHash("Run");
        private static readonly int KickHash = Animator.StringToHash("Kick");
        private static readonly int CelebrateHash = Animator.StringToHash("Celebrate");
        private static readonly int DisappointedHash = Animator.StringToHash("Disappointed");
        private static readonly int IdleHash = Animator.StringToHash("Idle");

        public void ResetToStart()
        {
            StopAllCoroutines();
            if (idleStartPoint != null)
            {
                transform.position = idleStartPoint.position;
                transform.rotation = idleStartPoint.rotation;
            }
            if (animator != null) animator.Play(IdleHash);
        }

        public Coroutine RunAndKick(Action onKick, Action onComplete)
        {
            return StartCoroutine(RunAndKickRoutine(onKick, onComplete));
        }

        private IEnumerator RunAndKickRoutine(Action onKick, Action onComplete)
        {
            Vector3 start = transform.position;
            Vector3 end = ballRestPoint != null
                ? ballRestPoint.position - (ballRestPoint.position - start).normalized * 0.6f
                : start;

            if (animator != null) animator.SetTrigger(RunHash);

            float t = 0f;
            while (t < runDuration)
            {
                t += Time.deltaTime;
                float u = runEase.Evaluate(Mathf.Clamp01(t / runDuration));
                Vector3 pos = Vector3.Lerp(start, end, u);
                pos.y += Mathf.Abs(Mathf.Sin(u * Mathf.PI * 4f)) * 0.03f;
                transform.position = pos;
                if (ballRestPoint != null)
                {
                    Vector3 look = (ballRestPoint.position - transform.position);
                    look.y = 0f;
                    if (look.sqrMagnitude > 0.0001f)
                        transform.rotation = Quaternion.LookRotation(look.normalized);
                }
                yield return null;
            }

            if (animator != null) animator.SetTrigger(KickHash);
            yield return new WaitForSeconds(kickDelay);

            onKick?.Invoke();

            yield return new WaitForSeconds(followThroughDuration);
            onComplete?.Invoke();
        }

        public void PlayResultAnimation(ShotResult result)
        {
            if (animator == null) return;
            animator.SetTrigger(result == ShotResult.Goal ? CelebrateHash : DisappointedHash);
        }
    }
}
