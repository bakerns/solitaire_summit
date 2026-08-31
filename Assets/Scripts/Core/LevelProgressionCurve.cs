using System;

namespace SolitaireSummit.Core
{
    // Flat sawtooth: a short easy runway, then repeating 15-level cycles
    // that climb Easy → Medium → Hard → Very Hard and drop back to the
    // same easy floor. Later cycles are not harder than early ones.
    public static class LevelProgressionCurve
    {
        public const int OnboardingLevels = 12;
        public const int CyclePeriod = 15;
        public const double StartingDifficulty = 8.0;
        public const double CycleFloor = 16.0;
        public const double CycleAmplitude = 18.0;
        public const int TimeLimitSeconds = 240;
        public const int PeakTimeLimitSeconds = 180;
        public const int MinimumTargetScore = 50;

        public static double AuthoredMin => StartingDifficulty;

        public static double AuthoredMax => Clamp(CycleFloor + CycleAmplitude, 1.0, 100.0);

        public static bool IsOnboarding(int levelId)
        {
            return SummitLevelCatalog.ClampLevelId(levelId) <= OnboardingLevels;
        }

        public static int CycleIndex(int levelId)
        {
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            if (IsOnboarding(levelId))
            {
                return -1;
            }

            return (levelId - OnboardingLevels - 1) / CyclePeriod;
        }

        public static int CyclePhase(int levelId)
        {
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            if (IsOnboarding(levelId))
            {
                return -1;
            }

            return (levelId - OnboardingLevels - 1) % CyclePeriod;
        }

        public static bool IsCyclePeak(int levelId)
        {
            var phase = CyclePhase(levelId);
            return phase >= CyclePeriod - 3;
        }

        public static bool IsCycleRelief(int levelId)
        {
            var phase = CyclePhase(levelId);
            return phase >= 0 && phase <= 2;
        }

        public static double CycleStress(int levelId)
        {
            var phase = CyclePhase(levelId);
            if (phase < 0)
            {
                return 0.0;
            }

            return phase / (double)(CyclePeriod - 1);
        }

        public static PuzzleDifficultyTier BandForLevel(int levelId)
        {
            if (SummitLevelCatalog.ClampLevelId(levelId) <= 3)
            {
                return PuzzleDifficultyTier.Tutorial;
            }

            if (IsOnboarding(levelId))
            {
                return PuzzleDifficultyTier.Easy;
            }

            var stress = CycleStress(levelId);
            if (stress < 0.25)
            {
                return PuzzleDifficultyTier.Easy;
            }

            if (stress < 0.50)
            {
                return PuzzleDifficultyTier.Medium;
            }

            if (stress < 0.80)
            {
                return PuzzleDifficultyTier.Hard;
            }

            return PuzzleDifficultyTier.Expert;
        }

        public static double DifficultyForLevel(int levelId)
        {
            levelId = SummitLevelCatalog.ClampLevelId(levelId);
            if (IsOnboarding(levelId))
            {
                var runway = Math.Max(1, OnboardingLevels - 1);
                var t = (levelId - 1) / (double)runway;
                return Math.Round(Lerp(StartingDifficulty, CycleFloor, t), 2);
            }

            return Math.Round(Clamp(CycleFloor + CycleAmplitude * CycleStress(levelId), 1.0, 100.0), 2);
        }

        public static int TimeLimitForLevel(int levelId)
        {
            var squeezed = TimeLimitSeconds - (TimeLimitSeconds - PeakTimeLimitSeconds) * CycleStress(levelId);
            return (int)(Math.Round(squeezed / 5.0) * 5.0);
        }

        public static int ScoreForDifficulty(double difficulty)
        {
            var t = Clamp((difficulty - StartingDifficulty) / Math.Max(1.0, AuthoredMax - StartingDifficulty), 0.0, 1.0);
            var score = 700.0 + 3100.0 * t;
            return RoundTo25((int)Math.Round(score));
        }

        public static int TargetScoreForLevel(int levelId)
        {
            return ScoreForDifficulty(DifficultyForLevel(levelId));
        }

        public static int TargetScoreForAttempt(int levelId, int puzzleEstimatedTarget, int puzzleScoreCeiling)
        {
            var curveScore = TargetScoreForLevel(levelId);
            var puzzleScore = Math.Max(MinimumTargetScore, puzzleEstimatedTarget);
            var blended = (int)Math.Round(curveScore * 0.45 + puzzleScore * 0.55);
            var ceilingCap = puzzleScoreCeiling > MinimumTargetScore
                ? Math.Max(MinimumTargetScore, puzzleScoreCeiling - 150)
                : int.MaxValue;
            return RoundTo25(Math.Max(MinimumTargetScore, Math.Min(blended, ceilingCap)));
        }

        public static int TwoStarScore(int oneStarScore, int threeStarScore)
        {
            if (threeStarScore <= oneStarScore)
            {
                return oneStarScore;
            }

            return (int)Math.Floor(oneStarScore + (threeStarScore - oneStarScore) * 0.5 + 0.5);
        }

        public static int ThreeStarScore(int oneStarScore, int puzzleScoreCeiling)
        {
            var fromCurve = RoundTo25((int)Math.Round(oneStarScore * 1.85));
            var fromCeiling = Math.Max(oneStarScore + 250, RoundTo25(puzzleScoreCeiling));
            return Math.Max(fromCurve, fromCeiling);
        }

        public static int PeakLevel(int cycleIndex)
        {
            if (cycleIndex < 0)
            {
                return OnboardingLevels;
            }

            return OnboardingLevels + (cycleIndex + 1) * CyclePeriod;
        }

        private static double Lerp(double from, double to, double t)
        {
            return from + (to - from) * Clamp(t, 0.0, 1.0);
        }

        private static double Clamp(double value, double min, double max)
        {
            if (value < min)
            {
                return min;
            }

            return value > max ? max : value;
        }

        private static int RoundTo25(int value)
        {
            return (int)(Math.Round(value / 25.0) * 25);
        }
    }
}
