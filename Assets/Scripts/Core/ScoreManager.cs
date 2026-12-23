using System;
using System.Collections.Generic;

namespace PenaltyShootout
{
    public class ScoreManager : UnityEngine.MonoBehaviour
    {
        public const int MaxPenalties = 5;

        public int TotalGoals { get; private set; }
        public int TotalSaves { get; private set; }
        public int TotalMisses { get; private set; }
        public int CurrentPenaltyNumber { get; private set; } = 1;

        public List<ShotResult> History { get; } = new List<ShotResult>(MaxPenalties);

        public event Action OnScoreChanged;
        public event Action<ShotResult> OnPenaltyRecorded;
        public event Action OnMatchComplete;

        public bool IsMatchComplete => History.Count >= MaxPenalties;

        public void ResetMatch()
        {
            TotalGoals = 0;
            TotalSaves = 0;
            TotalMisses = 0;
            CurrentPenaltyNumber = 1;
            History.Clear();
            OnScoreChanged?.Invoke();
        }

        public void RecordResult(ShotResult result)
        {
            History.Add(result);
            switch (result)
            {
                case ShotResult.Goal: TotalGoals++; break;
                case ShotResult.Saved: TotalSaves++; break;
                case ShotResult.Miss: TotalMisses++; break;
            }

            OnPenaltyRecorded?.Invoke(result);
            OnScoreChanged?.Invoke();

            if (IsMatchComplete)
            {
                OnMatchComplete?.Invoke();
            }
            else
            {
                CurrentPenaltyNumber++;
            }
        }

        public string GetMatchResultLabel()
        {
            if (TotalGoals >= 4) return "OUTSTANDING!";
            if (TotalGoals >= 3) return "WELL DONE!";
            if (TotalGoals >= 1) return "GOOD EFFORT";
            return "TRY AGAIN";
        }
    }
}
