using System;

namespace SolitaireSummit.Core
{
    [Serializable]
    public struct ScoringState
    {
        public int Score;
        public int Streak;
        public int Matches;
        public int StreakBonus;
        public int RedrawPenalty;
        public int StonesRemaining;
        public int CompletionBonus;
        public int TimeBonus;
        public int PeakStreak;
        public int MatchCount;
        public int RedrawCount;
    }
}
