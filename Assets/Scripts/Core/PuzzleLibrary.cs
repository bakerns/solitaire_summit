using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace SolitaireSummit.Core
{
    public sealed class PuzzleLibrary
    {
        private readonly Dictionary<int, PuzzleRecord> _puzzles;
        private readonly Dictionary<int, LevelPuzzlePool> _levels;

        public PuzzleLibrary(IEnumerable<PuzzleRecord> puzzles, IEnumerable<LevelPuzzlePool> levels)
        {
            _puzzles = new Dictionary<int, PuzzleRecord>();
            if (puzzles != null)
            {
                foreach (var puzzle in puzzles)
                {
                    _puzzles[puzzle.Seed] = puzzle;
                }
            }

            _levels = new Dictionary<int, LevelPuzzlePool>();
            if (levels != null)
            {
                foreach (var level in levels)
                {
                    _levels[level.LevelId] = level;
                }
            }
        }

        public int PuzzleCount => _puzzles.Count;
        public int LevelCount => _levels.Count;

        public PuzzleRecord[] AllPuzzles()
        {
            var puzzles = new List<PuzzleRecord>(_puzzles.Count);
            foreach (var puzzle in _puzzles.Values)
            {
                puzzles.Add(puzzle);
            }

            puzzles.Sort((a, b) => a.Seed.CompareTo(b.Seed));
            return puzzles.ToArray();
        }

        public bool TryGetPuzzle(int seed, out PuzzleRecord puzzle)
        {
            return _puzzles.TryGetValue(seed, out puzzle);
        }

        public bool TryGetLevelPool(int levelId, out LevelPuzzlePool pool)
        {
            return _levels.TryGetValue(levelId, out pool);
        }

        public int SelectSeed(int levelId, int previousSeed)
        {
            if (_levels.TryGetValue(levelId, out var pool) && pool.Seeds.Length > 0)
            {
                return pool.SelectSeed(previousSeed);
            }

            return FallbackSeed(levelId, previousSeed);
        }

        public static int FallbackSeed(int levelId, int previousSeed)
        {
            unchecked
            {
                var mixed = (uint)levelId * 747796405u + (uint)previousSeed * 2891336453u + 2246822519u;
                var seed = (int)(mixed % 2000000000u) + 1;
                return seed == previousSeed ? seed + 1 : seed;
            }
        }

        public string ToJson()
        {
            var builder = new StringBuilder();
            builder.Append("{\"puzzles\":[");
            var puzzleList = new List<PuzzleRecord>(_puzzles.Values);
            puzzleList.Sort((a, b) => a.Seed.CompareTo(b.Seed));
            var first = true;
            foreach (var puzzle in puzzleList)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append("{\"seed\":").Append(puzzle.Seed);
                builder.Append(",\"difficulty\":").Append(puzzle.DifficultyScore.ToString("0.##", CultureInfo.InvariantCulture));
                builder.Append(",\"peakDifficulty\":").Append(puzzle.PeakDifficultyScore.ToString("0.##", CultureInfo.InvariantCulture));
                builder.Append(",\"tier\":\"").Append(puzzle.Tier).Append('"');
                builder.Append(",\"target\":").Append(puzzle.EstimatedTargetScore);
                builder.Append(",\"ceiling\":").Append(puzzle.ScoreCeiling);
                builder.Append('}');
            }

            builder.Append("],\"levels\":[");
            var levelList = new List<LevelPuzzlePool>(_levels.Values);
            levelList.Sort((a, b) => a.LevelId.CompareTo(b.LevelId));
            first = true;
            foreach (var level in levelList)
            {
                if (!first)
                {
                    builder.Append(',');
                }

                first = false;
                builder.Append("{\"id\":").Append(level.LevelId);
                builder.Append(",\"difficulty\":").Append(level.TargetDifficulty.ToString("0.##", CultureInfo.InvariantCulture));
                builder.Append(",\"target\":").Append(level.TargetScore);
                builder.Append(",\"seeds\":[");
                for (var i = 0; i < level.Seeds.Length; i++)
                {
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(level.Seeds[i]);
                }

                builder.Append("]}");
            }

            builder.Append("]}");
            return builder.ToString();
        }

        public static PuzzleLibrary Parse(string json)
        {
            var puzzles = new List<PuzzleRecord>();
            var levels = new List<LevelPuzzlePool>();
            if (string.IsNullOrEmpty(json))
            {
                return new PuzzleLibrary(puzzles, levels);
            }

            foreach (var body in ExtractObjects(json, "puzzles"))
            {
                var seed = ReadInt(body, "seed");
                var difficulty = ReadDouble(body, "difficulty");
                var peakDifficulty = body.IndexOf("\"peakDifficulty\"", StringComparison.Ordinal) >= 0
                    ? ReadDouble(body, "peakDifficulty")
                    : difficulty;
                var target = ReadInt(body, "target");
                var ceiling = ReadInt(body, "ceiling");
                var tierName = ReadString(body, "tier");
                var tier = Enum.TryParse(tierName, true, out PuzzleDifficultyTier parsed)
                    ? parsed
                    : PuzzleDifficultyEvaluator.TierForScore(difficulty);
                puzzles.Add(new PuzzleRecord(seed, difficulty, tier, target, ceiling, peakDifficulty));
            }

            foreach (var body in ExtractObjects(json, "levels"))
            {
                var id = ReadInt(body, "id");
                var difficulty = ReadDouble(body, "difficulty");
                var target = ReadInt(body, "target");
                var seeds = ReadIntArray(body, "seeds");
                levels.Add(new LevelPuzzlePool(id, difficulty, target, seeds));
            }

            return new PuzzleLibrary(puzzles, levels);
        }

        private static IEnumerable<string> ExtractObjects(string json, string arrayName)
        {
            var key = "\"" + arrayName + "\"";
            var start = json.IndexOf(key, StringComparison.Ordinal);
            if (start < 0)
            {
                yield break;
            }

            var bracket = json.IndexOf('[', start);
            if (bracket < 0)
            {
                yield break;
            }

            var depth = 0;
            var objectStart = -1;
            for (var i = bracket + 1; i < json.Length; i++)
            {
                var c = json[i];
                if (c == '{')
                {
                    if (depth == 0)
                    {
                        objectStart = i + 1;
                    }

                    depth++;
                }
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0 && objectStart >= 0)
                    {
                        yield return json.Substring(objectStart, i - objectStart);
                        objectStart = -1;
                    }
                }
                else if (c == ']' && depth == 0)
                {
                    yield break;
                }
            }
        }

        private static int ReadInt(string body, string key)
        {
            return (int)Math.Round(ReadDouble(body, key));
        }

        private static double ReadDouble(string body, string key)
        {
            var token = ReadRaw(body, key);
            return double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out var value) ? value : 0;
        }

        private static string ReadString(string body, string key)
        {
            var raw = ReadRaw(body, key);
            return raw.Trim('"');
        }

        private static int[] ReadIntArray(string body, string key)
        {
            var marker = "\"" + key + "\"";
            var start = body.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0)
            {
                return Array.Empty<int>();
            }

            var bracket = body.IndexOf('[', start);
            var end = body.IndexOf(']', bracket + 1);
            if (bracket < 0 || end < 0)
            {
                return Array.Empty<int>();
            }

            var inner = body.Substring(bracket + 1, end - bracket - 1);
            if (string.IsNullOrWhiteSpace(inner))
            {
                return Array.Empty<int>();
            }

            var parts = inner.Split(',');
            var values = new int[parts.Length];
            for (var i = 0; i < parts.Length; i++)
            {
                int.TryParse(parts[i].Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out values[i]);
            }

            return values;
        }

        private static string ReadRaw(string body, string key)
        {
            var marker = "\"" + key + "\"";
            var start = body.IndexOf(marker, StringComparison.Ordinal);
            if (start < 0)
            {
                return "0";
            }

            var colon = body.IndexOf(':', start);
            if (colon < 0)
            {
                return "0";
            }

            var i = colon + 1;
            while (i < body.Length && char.IsWhiteSpace(body[i]))
            {
                i++;
            }

            if (i < body.Length && body[i] == '"')
            {
                var close = body.IndexOf('"', i + 1);
                return close > i ? body.Substring(i, close - i + 1) : "\"\"";
            }

            var end = i;
            while (end < body.Length && body[end] != ',' && body[end] != '}' && body[end] != ']')
            {
                end++;
            }

            return body.Substring(i, end - i).Trim();
        }
    }
}
