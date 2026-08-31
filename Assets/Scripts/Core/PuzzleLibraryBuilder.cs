using System;
using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public static class PuzzleLibraryBuilder
    {
        public const int DefaultPuzzlesPerLevel = 8;
        public const double InitialMatchTolerance = 3.0;
        public const double MaxMatchTolerance = 12.0;

        public static List<PuzzleRecord> ScanSeeds(int startSeed, int count, Func<int, PuzzleDifficultyReport> analyze)
        {
            if (analyze == null)
            {
                throw new ArgumentNullException(nameof(analyze));
            }

            var records = new List<PuzzleRecord>(Math.Max(0, count));
            var end = startSeed + Math.Max(0, count);
            for (var seed = startSeed; seed < end; seed++)
            {
                if (seed == 0)
                {
                    continue;
                }

                records.Add(PuzzleRecord.FromReport(analyze(seed)));
            }

            return records;
        }

        public static PuzzleLibrary Assign(
            IReadOnlyList<PuzzleRecord> pool,
            int levelCount = SummitLevelCatalog.LevelCount,
            int puzzlesPerLevel = DefaultPuzzlesPerLevel)
        {
            if (pool == null || pool.Count == 0)
            {
                throw new ArgumentException("Puzzle pool is empty.", nameof(pool));
            }

            puzzlesPerLevel = Math.Max(1, puzzlesPerLevel);
            levelCount = Math.Max(1, levelCount);
            var remaining = new List<PuzzleRecord>(pool);
            remaining.Sort((a, b) => a.DifficultyScore.CompareTo(b.DifficultyScore));
            var standardLow = Percentile(remaining, 0.05, peak: false);
            var standardHigh = Math.Max(standardLow + 1.0, Percentile(remaining, 0.95, peak: false));
            var peakLow = Percentile(remaining, 0.05, peak: true);
            var peakHigh = Math.Max(peakLow + 1.0, Percentile(remaining, 0.95, peak: true));
            var levels = new List<LevelPuzzlePool>(levelCount);

            for (var levelId = 1; levelId <= levelCount; levelId++)
            {
                var authored = LevelProgressionCurve.DifficultyForLevel(levelId);
                var peak = UsesPeakTimerRanking(levelId);
                var poolLow = peak ? peakLow : standardLow;
                var poolHigh = peak ? peakHigh : standardHigh;
                var targetDifficulty = RemapToPool(authored, poolLow, poolHigh);
                var targetScore = LevelProgressionCurve.ScoreForDifficulty(authored);
                var seeds = PickSeeds(remaining, targetDifficulty, puzzlesPerLevel, peak);
                if (seeds.Count < puzzlesPerLevel)
                {
                    seeds.AddRange(PickSeeds(new List<PuzzleRecord>(pool), targetDifficulty, puzzlesPerLevel - seeds.Count, peak, seeds));
                }

                levels.Add(new LevelPuzzlePool(levelId, authored, targetScore, seeds.ToArray()));
            }

            return new PuzzleLibrary(pool, levels);
        }

        private static bool UsesPeakTimerRanking(int levelId)
        {
            return LevelProgressionCurve.IsCyclePeak(levelId) ||
                   LevelProgressionCurve.BandForLevel(levelId) == PuzzleDifficultyTier.Expert;
        }

        private static List<int> PickSeeds(
            List<PuzzleRecord> remaining,
            double targetDifficulty,
            int count,
            bool peak,
            List<int> alreadyChosen = null)
        {
            var chosen = new List<int>(count);
            var chosenSet = alreadyChosen != null ? new HashSet<int>(alreadyChosen) : new HashSet<int>();
            var tolerance = InitialMatchTolerance;
            while (chosen.Count < count && tolerance <= MaxMatchTolerance)
            {
                var bestIndex = -1;
                var bestDistance = double.MaxValue;
                for (var i = 0; i < remaining.Count; i++)
                {
                    var puzzle = remaining[i];
                    if (chosenSet.Contains(puzzle.Seed))
                    {
                        continue;
                    }

                    var distance = Math.Abs(puzzle.RankingScore(peak) - targetDifficulty);
                    if (distance > tolerance || distance >= bestDistance)
                    {
                        continue;
                    }

                    bestDistance = distance;
                    bestIndex = i;
                }

                if (bestIndex < 0)
                {
                    tolerance += 2.0;
                    continue;
                }

                Take(remaining, bestIndex, chosen, chosenSet);
            }

            while (chosen.Count < count)
            {
                var closest = ClosestIndex(remaining, targetDifficulty, chosenSet, peak);
                if (closest < 0)
                {
                    break;
                }

                Take(remaining, closest, chosen, chosenSet);
            }

            return chosen;
        }

        private static void Take(List<PuzzleRecord> remaining, int index, List<int> chosen, HashSet<int> chosenSet)
        {
            var selected = remaining[index];
            remaining.RemoveAt(index);
            chosen.Add(selected.Seed);
            chosenSet.Add(selected.Seed);
        }

        private static int ClosestIndex(List<PuzzleRecord> remaining, double targetDifficulty, HashSet<int> chosenSet, bool peak)
        {
            var bestIndex = -1;
            var bestDistance = double.MaxValue;
            for (var i = 0; i < remaining.Count; i++)
            {
                var puzzle = remaining[i];
                if (chosenSet.Contains(puzzle.Seed))
                {
                    continue;
                }

                var distance = Math.Abs(puzzle.RankingScore(peak) - targetDifficulty);
                if (distance >= bestDistance)
                {
                    continue;
                }

                bestDistance = distance;
                bestIndex = i;
            }

            return bestIndex;
        }

        private static double RemapToPool(double authoredDifficulty, double poolLow, double poolHigh)
        {
            var authoredLow = LevelProgressionCurve.AuthoredMin;
            var authoredHigh = Math.Max(authoredLow + 1.0, LevelProgressionCurve.AuthoredMax);
            var t = (authoredDifficulty - authoredLow) / Math.Max(1.0, authoredHigh - authoredLow);
            if (t < 0.0)
            {
                t = 0.0;
            }
            else if (t > 1.0)
            {
                t = 1.0;
            }

            return poolLow + t * (poolHigh - poolLow);
        }

        private static double Percentile(IReadOnlyList<PuzzleRecord> sorted, double percentile, bool peak)
        {
            if (sorted.Count == 1)
            {
                return sorted[0].RankingScore(peak);
            }

            var ranked = new List<PuzzleRecord>(sorted.Count);
            for (var i = 0; i < sorted.Count; i++)
            {
                ranked.Add(sorted[i]);
            }

            ranked.Sort((a, b) => a.RankingScore(peak).CompareTo(b.RankingScore(peak)));
            var index = (int)Math.Round((ranked.Count - 1) * percentile);
            if (index < 0)
            {
                index = 0;
            }
            else if (index >= ranked.Count)
            {
                index = ranked.Count - 1;
            }

            return ranked[index].RankingScore(peak);
        }
    }
}
