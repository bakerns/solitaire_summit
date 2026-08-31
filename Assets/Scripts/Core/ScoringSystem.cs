using System;

namespace SolitaireSummit.Core
{
    public sealed class ScoringSystem
    {
        public ScoringSystem(ScoringRules rules)
        {
            Rules = rules;
            State = new ScoringState();
        }

        public ScoringRules Rules { get; }
        public ScoringState State { get; private set; }
        public int StreakBoostPercent { get; set; }

        public int Score => State.Score;
        public int Streak => State.Streak;

        public void Restore(ScoringState state)
        {
            State = state;
            ClampNonNegative();
        }

        public ScoringState Snapshot()
        {
            return State;
        }

        public void ResetStreak()
        {
            var state = State;
            state.Streak = 0;
            State = state;
        }

        public int AwardStreakEvent()
        {
            var state = State;
            state.Streak += 1;

            var bonus = 0;
            if (state.Streak >= 2)
            {
                bonus = Math.Min(Rules.StreakStep * (state.Streak - 1), Rules.StreakCap);
            }

            var awarded = Rules.MatchPoints + bonus;
            if (StreakBoostPercent > 0 && bonus > 0)
            {
                bonus += bonus * StreakBoostPercent / 100;
                awarded = Rules.MatchPoints + bonus;
            }
            state.Score += awarded;
            state.Matches += Rules.MatchPoints;
            state.StreakBonus += bonus;
            state.MatchCount += 1;
            if (state.Streak > state.PeakStreak)
            {
                state.PeakStreak = state.Streak;
            }

            State = state;
            return awarded;
        }

        public void NoteRedraw()
        {
            var state = State;
            state.RedrawCount += 1;
            State = state;
        }

        public bool ApplyRedrawPenaltyIfNeeded()
        {
            if (State.Score <= 0 || Rules.RedrawPenalty <= 0)
            {
                return false;
            }

            var state = State;
            state.Score -= Rules.RedrawPenalty;
            state.RedrawPenalty += Rules.RedrawPenalty;
            State = state;
            ClampNonNegative();
            return true;
        }

        public void ApplyFinalScore(
            bool boardCleared,
            int remainingCount,
            double remainingSeconds,
            int pyramidRemovedCount,
            int totalPyramidTiles)
        {
            var state = State;
            var seconds = (int)Math.Ceiling(Math.Max(0, remainingSeconds));

            if (boardCleared)
            {
                var completion = Rules.CompletionBonus;
                var stones = Rules.StoneRemainingBonus * Math.Max(0, remainingCount);
                var time = (int)Math.Floor(Rules.TimeBonusMultiplier * seconds * 1.0 + 0.5);

                state.Score += completion + stones + time;
                state.CompletionBonus += completion;
                state.StonesRemaining += stones;
                state.TimeBonus += time;
            }
            else
            {
                var pctCleared = 0.0;
                if (totalPyramidTiles > 0)
                {
                    pctCleared = Math.Max(0, Math.Min(1, pyramidRemovedCount / (double)totalPyramidTiles));
                }

                var time = (int)Math.Floor(Rules.TimeBonusMultiplier * seconds * pctCleared + 0.5);
                state.Score += time;
                state.TimeBonus += time;
            }

            State = state;
            ClampNonNegative();
        }

        private void ClampNonNegative()
        {
            if (State.Score >= 0)
            {
                return;
            }

            var state = State;
            state.Score = 0;
            State = state;
        }
    }
}
