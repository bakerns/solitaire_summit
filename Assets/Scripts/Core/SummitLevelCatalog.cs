using System;
using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public readonly struct CampaignWorld
    {
        public CampaignWorld(int worldIndex, int firstLevelId, int lastLevelId, string name, string groundSheetResource)
        {
            WorldIndex = worldIndex;
            FirstLevelId = firstLevelId;
            LastLevelId = lastLevelId;
            Name = name ?? string.Empty;
            GroundSheetResource = groundSheetResource ?? string.Empty;
        }

        public int WorldIndex { get; }
        public int FirstLevelId { get; }
        public int LastLevelId { get; }
        public string Name { get; }
        public string GroundSheetResource { get; }
        public int LevelCount => LastLevelId - FirstLevelId + 1;

        public bool Contains(int levelId)
        {
            return levelId >= FirstLevelId && levelId <= LastLevelId;
        }

        public int ClampLevelId(int levelId)
        {
            if (levelId < FirstLevelId)
            {
                return FirstLevelId;
            }

            return levelId > LastLevelId ? LastLevelId : levelId;
        }

        public int GetUnlockedCount(int highestUnlockedLevelId)
        {
            if (highestUnlockedLevelId < FirstLevelId)
            {
                return 0;
            }

            if (highestUnlockedLevelId > LastLevelId)
            {
                return LevelCount;
            }

            return highestUnlockedLevelId - FirstLevelId + 1;
        }
    }

    public static class SummitLevelCatalog
    {
        public const int LevelsPerEpisode = 100;
        public const int EpisodeCount = 3;
        public const int LevelCount = LevelsPerEpisode * EpisodeCount;
        public const int ProductionWorldIndex = 0;

        private static readonly string[] EpisodeNames =
        {
            "Base Camp",
            "Frost Trail",
            "Summit Ridge"
        };

        private static readonly Dictionary<long, LevelDefinition> LevelCache = new Dictionary<long, LevelDefinition>();
        private static readonly Dictionary<int, PuzzleDifficultyReport> ReportCache = new Dictionary<int, PuzzleDifficultyReport>();
        private static PuzzleLibrary _library;

        public static PuzzleLibrary Library => _library;

        public static void SetLibrary(PuzzleLibrary library)
        {
            _library = library;
            LevelCache.Clear();
        }

        public static void ClearCache()
        {
            LevelCache.Clear();
            ReportCache.Clear();
        }

        public static int ClampEpisodeIndex(int episodeIndex)
        {
            if (episodeIndex < 0)
            {
                return 0;
            }

            var maxEpisodeIndex = (LevelCount - 1) / LevelsPerEpisode;
            return episodeIndex > maxEpisodeIndex ? maxEpisodeIndex : episodeIndex;
        }

        public static int ClampLevelId(int levelId)
        {
            if (levelId < 1)
            {
                return 1;
            }

            return levelId > LevelCount ? LevelCount : levelId;
        }

        public static int GetEpisodeIndex(int levelId)
        {
            return (ClampLevelId(levelId) - 1) / LevelsPerEpisode;
        }

        public static string GetEpisodeName(int episodeIndex)
        {
            episodeIndex = ClampEpisodeIndex(episodeIndex);
            return episodeIndex < EpisodeNames.Length ? EpisodeNames[episodeIndex] : "Peak " + (episodeIndex + 1);
        }

        public static int GetEpisodeStartLevel(int episodeIndex)
        {
            return ClampEpisodeIndex(episodeIndex) * LevelsPerEpisode + 1;
        }

        public static int GetEpisodeEndLevel(int episodeIndex)
        {
            return Math.Min(GetEpisodeStartLevel(episodeIndex) + LevelsPerEpisode - 1, LevelCount);
        }

        public static string GetGroundSheetResource(int worldIndex)
        {
            return "Solivere/ui/level_map/worlds/ground_sheet_" + (ClampEpisodeIndex(worldIndex) + 1).ToString("000");
        }

        public static CampaignWorld GetWorld(int worldIndex)
        {
            var index = ClampEpisodeIndex(worldIndex);
            return new CampaignWorld(
                index,
                GetEpisodeStartLevel(index),
                GetEpisodeEndLevel(index),
                GetEpisodeName(index),
                GetGroundSheetResource(index));
        }

        public static CampaignWorld GetProductionWorld()
        {
            return GetWorld(ProductionWorldIndex);
        }

        public static int GetSeedForLevel(int levelId)
        {
            return GetSeedForLevel(levelId, 0);
        }

        public static int GetSeedForLevel(int levelId, int previousSeed)
        {
            levelId = ClampLevelId(levelId);
            if (_library != null)
            {
                return _library.SelectSeed(levelId, previousSeed);
            }

            return PuzzleLibrary.FallbackSeed(levelId, previousSeed);
        }

        public static LevelDefinition GetLevel(int levelId)
        {
            return GetLevel(levelId, 0);
        }

        public static LevelDefinition GetLevel(int levelId, int previousSeed)
        {
            levelId = ClampLevelId(levelId);
            var seed = GetSeedForLevel(levelId, previousSeed);
            var cacheKey = ((long)levelId << 32) ^ (uint)seed;
            if (LevelCache.TryGetValue(cacheKey, out var cached))
            {
                return cached;
            }

            PuzzleRecord puzzle;
            if (_library != null && _library.TryGetPuzzle(seed, out puzzle))
            {
                var level = CreateLevel(levelId, puzzle);
                LevelCache[cacheKey] = level;
                return level;
            }

            var report = GetReport(seed);
            puzzle = PuzzleRecord.FromReport(report);
            var analyzed = CreateLevel(levelId, puzzle);
            LevelCache[cacheKey] = analyzed;
            return analyzed;
        }

        private static LevelDefinition CreateLevel(int levelId, PuzzleRecord puzzle)
        {
            var oneStar = LevelProgressionCurve.TargetScoreForAttempt(levelId, puzzle.EstimatedTargetScore, puzzle.ScoreCeiling);
            var threeStar = LevelProgressionCurve.ThreeStarScore(oneStar, puzzle.ScoreCeiling);
            var twoStar = LevelProgressionCurve.TwoStarScore(oneStar, threeStar);
            return new LevelDefinition(
                id: levelId,
                seed: puzzle.Seed,
                timeLimitSeconds: LevelProgressionCurve.TimeLimitForLevel(levelId),
                oneStarScore: oneStar,
                twoStarScore: twoStar,
                threeStarScore: threeStar,
                difficultyScore: puzzle.DifficultyScore);
        }

        private static PuzzleDifficultyReport GetReport(int seed)
        {
            if (ReportCache.TryGetValue(seed, out var cached))
            {
                return cached;
            }

            var report = PuzzleDifficultyEvaluator.AnalyzeStandard(seed);
            ReportCache[seed] = report;
            return report;
        }
    }
}
