using System;

namespace SolitaireSummit.Core
{
    public readonly struct LevelPuzzlePool
    {
        public LevelPuzzlePool(int levelId, double targetDifficulty, int targetScore, int[] seeds)
        {
            LevelId = levelId;
            TargetDifficulty = targetDifficulty;
            TargetScore = targetScore;
            Seeds = seeds ?? Array.Empty<int>();
        }

        public int LevelId { get; }
        public double TargetDifficulty { get; }
        public int TargetScore { get; }
        public int[] Seeds { get; }

        public int SelectSeed(int previousSeed)
        {
            if (Seeds.Length == 0)
            {
                return 0;
            }

            if (previousSeed == 0)
            {
                return Seeds[0];
            }

            var index = Array.IndexOf(Seeds, previousSeed);
            if (index < 0)
            {
                return Seeds[0];
            }

            return Seeds[(index + 1) % Seeds.Length];
        }
    }
}
