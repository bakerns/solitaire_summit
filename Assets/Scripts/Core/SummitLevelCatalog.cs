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

        private static readonly Dictionary<int, LevelDefinition> LevelCache = new Dictionary<int, LevelDefinition>();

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
            return "SolitaireSummit/ui/level_map/worlds/ground_sheet_" + (ClampEpisodeIndex(worldIndex) + 1).ToString("000");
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
            return ClampLevelId(levelId);
        }

        public static LevelDefinition GetLevel(int levelId)
        {
            levelId = ClampLevelId(levelId);
            if (LevelCache.TryGetValue(levelId, out var cached))
            {
                return cached;
            }

            var seed = GetSeedForLevel(levelId);
            var report = PuzzleDifficultyEvaluator.AnalyzeStandard(seed);
            var target = Math.Max(50, report.EstimatedTargetScore);
            var ceiling = Math.Max(target + 250, report.ScoreCeilingEstimate);
            var level = new LevelDefinition(
                id: levelId,
                seed: seed,
                timeLimitSeconds: 240,
                oneStarScore: target,
                twoStarScore: ceiling,
                threeStarScore: ceiling,
                difficultyScore: report.DifficultyScore);
            LevelCache[levelId] = level;
            return level;
        }
    }
}
