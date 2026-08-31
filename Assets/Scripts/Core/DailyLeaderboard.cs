using System;
using System.Collections.Generic;
using System.Globalization;

namespace SolitaireSummit.Core
{
    public readonly struct DailyLeaderboardStanding
    {
        public DailyLeaderboardStanding(bool available, int rank, int playerCount, int score, string dateKey)
        {
            Available = available;
            Rank = rank;
            PlayerCount = playerCount;
            Score = score;
            DateKey = dateKey ?? "";
        }

        public bool Available { get; }
        public int Rank { get; }
        public int PlayerCount { get; }
        public int Score { get; }
        public string DateKey { get; }

        public static DailyLeaderboardStanding None => new DailyLeaderboardStanding(false, 0, 0, 0, "");

        public string FormatLine()
        {
            if (!Available || Rank < 1 || PlayerCount < 1)
            {
                return "";
            }

            return "#" + Rank + " of " + PlayerCount;
        }
    }

    public readonly struct DailyLeaderboardQuery
    {
        public DailyLeaderboardQuery(bool succeeded, DailyLeaderboardStanding standing)
        {
            Succeeded = succeeded;
            Standing = standing;
        }

        public bool Succeeded { get; }
        public DailyLeaderboardStanding Standing { get; }

        public static DailyLeaderboardQuery Fail => new DailyLeaderboardQuery(false, DailyLeaderboardStanding.None);

        public static DailyLeaderboardQuery Ok(DailyLeaderboardStanding standing)
        {
            return new DailyLeaderboardQuery(true, standing);
        }
    }

    public interface IDailyLeaderboardClient
    {
        void Submit(string playerId, string dateKey, int score, Action<DailyLeaderboardStanding> completed);

        void GetStanding(string playerId, string dateKey, Action<DailyLeaderboardStanding> completed);

        void GetArchivedStanding(string playerId, string dateKey, Action<DailyLeaderboardQuery> completed);
    }

    public static class DailyLeaderboard
    {
        public const string UnityBoardId = "daily-puzzle";
        public const string RankingPlaceholder = "RANKING...";

        public static bool ShouldSubmit(RoundModePolicy policy)
        {
            return policy != null && policy.RecordsDailyPlayedOnEnd;
        }

        public static string FindArchivedVersionId(string json, string dateKey, string yesterdayDateKey = "")
        {
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(dateKey))
            {
                return "";
            }

            var resultsAt = json.IndexOf("\"results\"", StringComparison.OrdinalIgnoreCase);
            if (resultsAt < 0)
            {
                return "";
            }

            var arrayStart = json.IndexOf('[', resultsAt);
            if (arrayStart < 0)
            {
                return "";
            }

            var firstId = "";
            var depth = 0;
            var objectStart = -1;
            for (var i = arrayStart; i < json.Length; i++)
            {
                var c = json[i];
                if (c == '{')
                {
                    if (depth == 0)
                    {
                        objectStart = i;
                    }

                    depth++;
                    continue;
                }

                if (c == '}')
                {
                    depth--;
                    if (depth != 0 || objectStart < 0)
                    {
                        continue;
                    }

                    var obj = json.Substring(objectStart, i - objectStart + 1);
                    var id = ReadVersionId(obj);
                    if (string.IsNullOrEmpty(firstId) && !string.IsNullOrEmpty(id))
                    {
                        firstId = id;
                    }

                    if (!string.IsNullOrEmpty(id) && VersionMatchesDate(obj, dateKey))
                    {
                        return id;
                    }

                    objectStart = -1;
                    continue;
                }

                if (c == ']' && depth == 0)
                {
                    break;
                }
            }

            if (!string.IsNullOrEmpty(yesterdayDateKey) && dateKey == yesterdayDateKey)
            {
                return firstId;
            }

            return "";
        }

        private static string ReadVersionId(string json)
        {
            if (TryReadJsonString(json, "id", out var id) && !string.Equals(id, "current", StringComparison.OrdinalIgnoreCase))
            {
                return id;
            }

            if (TryReadJsonString(json, "versionId", out var versionId) &&
                !string.Equals(versionId, "current", StringComparison.OrdinalIgnoreCase))
            {
                return versionId;
            }

            return "";
        }

        private static bool VersionMatchesDate(string json, string dateKey)
        {
            if (TryReadJsonString(json, "end", out var end) || TryReadJsonString(json, "dateEnd", out end))
            {
                if (TryParseUtc(end, out var endUtc) &&
                    DailyPuzzleSchedule.FormatDateKey(endUtc.AddSeconds(-1)) == dateKey)
                {
                    return true;
                }
            }

            return (TryReadJsonString(json, "start", out var start) || TryReadJsonString(json, "dateStart", out start)) &&
                TryParseUtc(start, out var startUtc) &&
                DailyPuzzleSchedule.FormatDateKey(startUtc) == dateKey;
        }

        private static bool TryParseUtc(string value, out DateTime utc)
        {
            return DateTime.TryParse(
                value,
                CultureInfo.InvariantCulture,
                DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal,
                out utc);
        }

        private static bool TryReadJsonString(string json, string key, out string value)
        {
            value = "";
            if (string.IsNullOrEmpty(json) || string.IsNullOrEmpty(key))
            {
                return false;
            }

            var needle = "\"" + key + "\"";
            var index = json.IndexOf(needle, StringComparison.OrdinalIgnoreCase);
            if (index < 0)
            {
                return false;
            }

            index = json.IndexOf(':', index + needle.Length);
            if (index < 0)
            {
                return false;
            }

            index++;
            while (index < json.Length && char.IsWhiteSpace(json[index]))
            {
                index++;
            }

            if (index >= json.Length || json[index] != '"')
            {
                return false;
            }

            index++;
            var end = index;
            while (end < json.Length && json[end] != '"')
            {
                if (json[end] == '\\' && end + 1 < json.Length)
                {
                    end += 2;
                    continue;
                }

                end++;
            }

            if (end >= json.Length)
            {
                return false;
            }

            value = json.Substring(index, end - index);
            return true;
        }
    }

    public sealed class MemoryDailyLeaderboard : IDailyLeaderboardClient
    {
        private readonly Dictionary<string, Dictionary<string, Entry>> _boards =
            new Dictionary<string, Dictionary<string, Entry>>();
        private readonly Dictionary<string, Dictionary<string, Entry>> _archives =
            new Dictionary<string, Dictionary<string, Entry>>();
        private int _sequence;

        public DailyLeaderboardStanding Submit(string playerId, string dateKey, int score)
        {
            if (string.IsNullOrEmpty(playerId) || string.IsNullOrEmpty(dateKey))
            {
                return DailyLeaderboardStanding.None;
            }

            if (!_boards.TryGetValue(dateKey, out var board))
            {
                board = new Dictionary<string, Entry>();
                _boards[dateKey] = board;
            }

            if (!board.TryGetValue(playerId, out var existing) || score > existing.Score)
            {
                board[playerId] = new Entry(score, _sequence++);
            }

            return StandingFor(board, playerId, dateKey);
        }

        public DailyLeaderboardStanding Get(string playerId, string dateKey)
        {
            if (string.IsNullOrEmpty(playerId) ||
                string.IsNullOrEmpty(dateKey) ||
                !_boards.TryGetValue(dateKey, out var board))
            {
                return DailyLeaderboardStanding.None;
            }

            return StandingFor(board, playerId, dateKey);
        }

        public void Submit(string playerId, string dateKey, int score, Action<DailyLeaderboardStanding> completed)
        {
            completed?.Invoke(Submit(playerId, dateKey, score));
        }

        public void GetStanding(string playerId, string dateKey, Action<DailyLeaderboardStanding> completed)
        {
            completed?.Invoke(Get(playerId, dateKey));
        }

        public void ArchiveDay(string dateKey)
        {
            if (string.IsNullOrEmpty(dateKey) || !_boards.TryGetValue(dateKey, out var board))
            {
                return;
            }

            _archives[dateKey] = board;
            _boards.Remove(dateKey);
        }

        public DailyLeaderboardStanding GetArchived(string playerId, string dateKey)
        {
            if (string.IsNullOrEmpty(playerId) ||
                string.IsNullOrEmpty(dateKey) ||
                !_archives.TryGetValue(dateKey, out var board))
            {
                return DailyLeaderboardStanding.None;
            }

            return StandingFor(board, playerId, dateKey);
        }

        public void GetArchivedStanding(string playerId, string dateKey, Action<DailyLeaderboardQuery> completed)
        {
            if (string.IsNullOrEmpty(dateKey) || !_archives.ContainsKey(dateKey))
            {
                completed?.Invoke(DailyLeaderboardQuery.Fail);
                return;
            }

            completed?.Invoke(DailyLeaderboardQuery.Ok(GetArchived(playerId, dateKey)));
        }

        private static DailyLeaderboardStanding StandingFor(
            Dictionary<string, Entry> board,
            string playerId,
            string dateKey)
        {
            if (!board.TryGetValue(playerId, out var mine))
            {
                return DailyLeaderboardStanding.None;
            }

            var rank = 1;
            foreach (var pair in board)
            {
                if (pair.Key == playerId)
                {
                    continue;
                }

                var other = pair.Value;
                if (other.Score > mine.Score ||
                    (other.Score == mine.Score && other.Order < mine.Order))
                {
                    rank++;
                }
            }

            return new DailyLeaderboardStanding(true, rank, board.Count, mine.Score, dateKey);
        }

        private readonly struct Entry
        {
            public Entry(int score, int order)
            {
                Score = score;
                Order = order;
            }

            public int Score { get; }
            public int Order { get; }
        }
    }
}
