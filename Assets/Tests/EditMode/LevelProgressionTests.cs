using System.Collections.Generic;
using NUnit.Framework;
using SolitaireSummit.Core;

namespace SolitaireSummit.Tests.EditMode
{
    public sealed class LevelProgressionTests
    {
        [TearDown]
        public void TearDown()
        {
            SummitLevelCatalog.SetLibrary(null);
            SummitLevelCatalog.ClearCache();
        }

        [Test]
        public void DifficultyStartsEasyThenRepeatsAFlatSawtooth()
        {
            var level1 = LevelProgressionCurve.DifficultyForLevel(1);
            var onboardingEnd = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.OnboardingLevels);
            var firstRelief = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.OnboardingLevels + 1);
            var firstPeak = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.PeakLevel(0));
            var firstDrop = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.PeakLevel(0) + 1);
            var laterPeak = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.PeakLevel(4));
            var laterRelief = LevelProgressionCurve.DifficultyForLevel(LevelProgressionCurve.PeakLevel(3) + 1);

            Assert.Less(level1, 12.0);
            Assert.Greater(onboardingEnd, level1);
            Assert.Less(onboardingEnd, firstPeak);
            Assert.Less(firstRelief, firstPeak);
            Assert.Less(firstDrop, firstPeak);
            Assert.AreEqual(firstPeak, laterPeak);
            Assert.AreEqual(firstRelief, laterRelief);
            Assert.IsTrue(LevelProgressionCurve.IsOnboarding(1));
            Assert.IsTrue(LevelProgressionCurve.IsCyclePeak(LevelProgressionCurve.PeakLevel(0)));
            Assert.IsTrue(LevelProgressionCurve.IsCycleRelief(LevelProgressionCurve.PeakLevel(0) + 1));
        }

        [Test]
        public void EachCycleClimbsEasyMediumHardVeryHard()
        {
            var start = LevelProgressionCurve.OnboardingLevels + 1;
            var previous = LevelProgressionCurve.DifficultyForLevel(start);
            for (var phase = 1; phase < LevelProgressionCurve.CyclePeriod; phase++)
            {
                var current = LevelProgressionCurve.DifficultyForLevel(start + phase);
                Assert.Greater(current, previous);
                previous = current;
            }

            Assert.AreEqual(PuzzleDifficultyTier.Tutorial, LevelProgressionCurve.BandForLevel(1));
            Assert.AreEqual(PuzzleDifficultyTier.Easy, LevelProgressionCurve.BandForLevel(start));
            Assert.AreEqual(PuzzleDifficultyTier.Medium, LevelProgressionCurve.BandForLevel(start + 6));
            Assert.AreEqual(PuzzleDifficultyTier.Hard, LevelProgressionCurve.BandForLevel(start + 10));
            Assert.AreEqual(PuzzleDifficultyTier.Expert, LevelProgressionCurve.BandForLevel(start + 14));
        }

        [Test]
        public void PeakLevelsTightenTheTimerAndRaiseTheTarget()
        {
            var easyTime = LevelProgressionCurve.TimeLimitForLevel(1);
            var peakTime = LevelProgressionCurve.TimeLimitForLevel(LevelProgressionCurve.PeakLevel(0));
            Assert.AreEqual(LevelProgressionCurve.TimeLimitSeconds, easyTime);
            Assert.Less(peakTime, easyTime);
            Assert.GreaterOrEqual(peakTime, LevelProgressionCurve.PeakTimeLimitSeconds);
        }

        [Test]
        public void TargetScoresFollowDifficultyAndStayBelowPuzzleCeiling()
        {
            var easy = LevelProgressionCurve.TargetScoreForAttempt(1, 900, 1400);
            var hard = LevelProgressionCurve.TargetScoreForAttempt(80, 3200, 3600);

            Assert.Greater(hard, easy);
            Assert.LessOrEqual(easy, 1400 - 150);
            Assert.LessOrEqual(hard, 3600 - 150);
            Assert.AreEqual(0, easy % 25);

            var relief = LevelProgressionCurve.OnboardingLevels + 1;
            var samePuzzleEarly = LevelProgressionCurve.TargetScoreForAttempt(relief, 2000, 4000);
            var samePuzzleLate = LevelProgressionCurve.TargetScoreForAttempt(relief + LevelProgressionCurve.CyclePeriod * 4, 2000, 4000);
            Assert.AreEqual(samePuzzleEarly, samePuzzleLate);
        }

        [Test]
        public void PuzzleLibraryRotatesSeedsOnRetryWithoutRepeatingTheLastPuzzle()
        {
            var puzzles = new[]
            {
                new PuzzleRecord(11, 20, PuzzleDifficultyTier.Easy, 800, 1200),
                new PuzzleRecord(22, 21, PuzzleDifficultyTier.Easy, 825, 1225),
                new PuzzleRecord(33, 22, PuzzleDifficultyTier.Easy, 850, 1250)
            };
            var levels = new[]
            {
                new LevelPuzzlePool(1, 20, 800, new[] { 11, 22, 33 })
            };
            var library = new PuzzleLibrary(puzzles, levels);

            Assert.AreEqual(11, library.SelectSeed(1, 0));
            Assert.AreEqual(22, library.SelectSeed(1, 11));
            Assert.AreEqual(33, library.SelectSeed(1, 22));
            Assert.AreEqual(11, library.SelectSeed(1, 33));
            Assert.AreNotEqual(22, library.SelectSeed(1, 22));
        }

        [Test]
        public void PuzzleLibraryRoundTripsJson()
        {
            var puzzles = new[]
            {
                new PuzzleRecord(4, 46.61, PuzzleDifficultyTier.Medium, 4575, 6300)
            };
            var levels = new[]
            {
                new LevelPuzzlePool(1, 14, 700, new[] { 4 })
            };
            var json = new PuzzleLibrary(puzzles, levels).ToJson();
            var parsed = PuzzleLibrary.Parse(json);

            Assert.IsTrue(parsed.TryGetPuzzle(4, out var puzzle));
            Assert.AreEqual(46.61, puzzle.DifficultyScore, 0.001);
            Assert.AreEqual(46.61, puzzle.PeakDifficultyScore, 0.001);
            Assert.AreEqual(PuzzleDifficultyTier.Medium, puzzle.Tier);
            Assert.AreEqual(4575, puzzle.EstimatedTargetScore);
            Assert.IsTrue(parsed.TryGetLevelPool(1, out var pool));
            CollectionAssert.AreEqual(new[] { 4 }, pool.Seeds);
        }

        [Test]
        public void BuilderAssignsEasierPuzzlesToEarlierLevels()
        {
            var pool = new List<PuzzleRecord>();
            for (var i = 0; i < 40; i++)
            {
                var difficulty = 20.0 + i * 1.5;
                pool.Add(new PuzzleRecord(100 + i, difficulty, PuzzleDifficultyEvaluator.TierForScore(difficulty), 800 + i * 50, 2000 + i * 50));
            }

            var library = PuzzleLibraryBuilder.Assign(pool, levelCount: 67, puzzlesPerLevel: 3);
            Assert.IsTrue(library.TryGetLevelPool(3, out var first));
            Assert.IsTrue(library.TryGetLevelPool(67, out var last));
            Assert.AreEqual(3, first.Seeds.Length);
            Assert.AreEqual(3, last.Seeds.Length);
            CollectionAssert.AllItemsAreUnique(first.Seeds);
            CollectionAssert.AllItemsAreUnique(last.Seeds);

            library.TryGetPuzzle(first.Seeds[0], out var firstPuzzle);
            library.TryGetPuzzle(last.Seeds[0], out var lastPuzzle);
            Assert.Less(firstPuzzle.DifficultyScore, lastPuzzle.DifficultyScore);
        }

        [Test]
        public void CatalogServesDifferentSeedsAndStableCurveTargetsFromTheLibrary()
        {
            var puzzles = new[]
            {
                new PuzzleRecord(201, 18, PuzzleDifficultyTier.Easy, 900, 1400),
                new PuzzleRecord(202, 19, PuzzleDifficultyTier.Easy, 925, 1425)
            };
            var library = new PuzzleLibrary(
                puzzles,
                new[] { new LevelPuzzlePool(1, 14, 700, new[] { 201, 202 }) });
            SummitLevelCatalog.SetLibrary(library);

            var first = SummitLevelCatalog.GetLevel(1, 0);
            var retry = SummitLevelCatalog.GetLevel(1, (int)first.Seed);

            Assert.AreEqual(201, (int)first.Seed);
            Assert.AreEqual(202, (int)retry.Seed);
            Assert.AreNotEqual(first.Seed, retry.Seed);
            Assert.AreEqual(1, first.Id);
            Assert.Greater(first.TwoStarScore, first.OneStarScore);
            Assert.Greater(retry.ThreeStarScore, retry.TwoStarScore);
        }

        [Test]
        public void FallbackSeedChangesWhenThePreviousSeedIsSupplied()
        {
            var first = PuzzleLibrary.FallbackSeed(12, 0);
            var second = PuzzleLibrary.FallbackSeed(12, first);
            Assert.AreNotEqual(first, second);
            Assert.AreEqual(first, PuzzleLibrary.FallbackSeed(12, 0));
        }

        [Test]
        public void BuilderPrefersPeakTimerRankingOnCyclePeaks()
        {
            var pool = new List<PuzzleRecord>();
            for (var i = 0; i < 24; i++)
            {
                pool.Add(new PuzzleRecord(
                    300 + i,
                    25.0,
                    PuzzleDifficultyTier.Medium,
                    1000,
                    2000,
                    10.0 + i));
            }

            var library = PuzzleLibraryBuilder.Assign(pool, levelCount: 67, puzzlesPerLevel: 3);
            Assert.IsTrue(library.TryGetLevelPool(LevelProgressionCurve.PeakLevel(0), out var peak));
            Assert.IsTrue(library.TryGetLevelPool(LevelProgressionCurve.OnboardingLevels + 1, out var relief));

            library.TryGetPuzzle(peak.Seeds[0], out var peakPuzzle);
            library.TryGetPuzzle(relief.Seeds[0], out var reliefPuzzle);
            Assert.Greater(peakPuzzle.PeakDifficultyScore, reliefPuzzle.PeakDifficultyScore);
        }

        [Test]
        public void LibraryParseFallsBackToDifficultyWhenPeakScoreIsMissing()
        {
            const string json = "{\"puzzles\":[{\"seed\":9,\"difficulty\":22.5,\"tier\":\"Easy\",\"target\":800,\"ceiling\":1200}],\"levels\":[{\"id\":1,\"difficulty\":14,\"target\":700,\"seeds\":[9]}]}";
            var parsed = PuzzleLibrary.Parse(json);

            Assert.IsTrue(parsed.TryGetPuzzle(9, out var puzzle));
            Assert.AreEqual(22.5, puzzle.DifficultyScore, 0.001);
            Assert.AreEqual(22.5, puzzle.PeakDifficultyScore, 0.001);
        }
    }
}
