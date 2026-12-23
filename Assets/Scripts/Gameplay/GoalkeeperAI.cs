using System;
using System.Collections;
using UnityEngine;

namespace PenaltyShootout
{
    public class GoalkeeperAI : MonoBehaviour
    {
        [Serializable]
        public struct DifficultyProfile
        {
            public float reactionTime;
            public float correctGuessChance;
            public float diveSpeed;
        }

        public Animator animator;
        public Transform centerPoint;
        public Transform leftPoint;
        public Transform rightPoint;
        public Transform highLeftPoint;
        public Transform highRightPoint;

        public DifficultyProfile easy = new DifficultyProfile { reactionTime = 0.55f, correctGuessChance = 0.25f, diveSpeed = 3.5f };
        public DifficultyProfile medium = new DifficultyProfile { reactionTime = 0.4f, correctGuessChance = 0.4f, diveSpeed = 4.5f };
        public DifficultyProfile hard = new DifficultyProfile { reactionTime = 0.28f, correctGuessChance = 0.58f, diveSpeed = 5.5f };
        public DifficultyProfile professional = new DifficultyProfile { reactionTime = 0.18f, correctGuessChance = 0.72f, diveSpeed = 6.5f };

        private static readonly int DiveLeftHash = Animator.StringToHash("DiveLeft");
        private static readonly int DiveRightHash = Animator.StringToHash("DiveRight");
        private static readonly int DiveCenterHash = Animator.StringToHash("DiveCenter");
        private static readonly int ReadyHash = Animator.StringToHash("Ready");
        private static readonly int RecoverHash = Animator.StringToHash("Recover");

        private Vector3 _homePosition;
        private Quaternion _homeRotation;

        private void Awake()
        {
            _homePosition = transform.position;
            _homeRotation = transform.rotation;
        }

        public void ResetToReady()
        {
            StopAllCoroutines();
            transform.position = _homePosition;
            transform.rotation = _homeRotation;
            if (animator != null) animator.Play(ReadyHash);
        }

        private DifficultyProfile GetProfile(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Easy: return easy;
                case Difficulty.Hard: return hard;
                case Difficulty.Professional: return professional;
                default: return medium;
            }
        }

        public void ReactToShot(TargetArea target, float power01, Difficulty difficulty)
        {
            StopAllCoroutines();
            StartCoroutine(DiveRoutine(target, power01, GetProfile(difficulty)));
        }

        private IEnumerator DiveRoutine(TargetArea target, float power01, DifficultyProfile profile)
        {
            float reaction = Mathf.Max(0.05f, profile.reactionTime - power01 * 0.05f);
            yield return new WaitForSeconds(reaction);

            TargetArea guessedArea = target;
            bool guessedCorrectly = UnityEngine.Random.value <= profile.correctGuessChance;
            if (!guessedCorrectly)
            {
                guessedArea = RandomOtherArea(target);
            }

            Transform destination = GetDivePointForArea(guessedArea);
            int animHash = GetAnimHashForArea(guessedArea);
            if (animator != null) animator.SetTrigger(animHash);

            Vector3 start = transform.position;
            Vector3 end = destination != null ? destination.position : start;
            float duration = Mathf.Max(0.15f, 1f / profile.diveSpeed);
            float t = 0f;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, end, Mathf.Clamp01(t / duration));
                yield return null;
            }

            yield return new WaitForSeconds(0.35f);
            yield return RecoverRoutine();
        }

        private IEnumerator RecoverRoutine()
        {
            if (animator != null) animator.SetTrigger(RecoverHash);
            Vector3 start = transform.position;
            float t = 0f;
            float duration = 0.6f;
            while (t < duration)
            {
                t += Time.deltaTime;
                transform.position = Vector3.Lerp(start, _homePosition, Mathf.Clamp01(t / duration));
                yield return null;
            }
            transform.rotation = _homeRotation;
        }

        private TargetArea RandomOtherArea(TargetArea actual)
        {
            Array values = Enum.GetValues(typeof(TargetArea));
            TargetArea result;
            int guard = 0;
            do
            {
                result = (TargetArea)values.GetValue(UnityEngine.Random.Range(0, values.Length));
                guard++;
            } while (result == actual && guard < 10);
            return result;
        }

        private Transform GetDivePointForArea(TargetArea area)
        {
            switch (area)
            {
                case TargetArea.TopLeft: return highLeftPoint;
                case TargetArea.TopRight: return highRightPoint;
                case TargetArea.TopCenter: return centerPoint;
                case TargetArea.MiddleLeft:
                case TargetArea.BottomLeft:
                    return leftPoint;
                case TargetArea.MiddleRight:
                case TargetArea.BottomRight:
                    return rightPoint;
                default:
                    return centerPoint;
            }
        }

        private int GetAnimHashForArea(TargetArea area)
        {
            switch (area)
            {
                case TargetArea.TopLeft:
                case TargetArea.MiddleLeft:
                case TargetArea.BottomLeft:
                    return DiveLeftHash;
                case TargetArea.TopRight:
                case TargetArea.MiddleRight:
                case TargetArea.BottomRight:
                    return DiveRightHash;
                default:
                    return DiveCenterHash;
            }
        }
    }
}
