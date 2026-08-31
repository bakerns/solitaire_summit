using System;
using UnityEngine;

namespace SolitaireSummit.Core
{
    public enum TutorialAction
    {
        None = 0,
        Match = 1,
        Draw = 2,
        Hold = 3,
        ClearComplete = 4
    }

    public enum TutorialHighlight
    {
        None = 0,
        Board = 1,
        DrawPile = 2,
        HoldSlot = 3,
        Timer = 4,
        Score = 5
    }

    [Serializable]
    public sealed class TutorialTileSpec
    {
        public string shape = "heart";
        public TileState state;
    }

    [Serializable]
    public sealed class TutorialPuzzle
    {
        public int[] rowCounts = { 1, 2 };
        public int drawPileCount = 2;
        public int drawCount = 1;
        public int timerLengthSeconds = 180;
        public TutorialTileSpec[] tiles = Array.Empty<TutorialTileSpec>();
    }

    [Serializable]
    public sealed class TutorialStep
    {
        public string id = "";
        public string title = "";
        public string body = "";
        public TutorialAction requiredAction;
        public TutorialHighlight highlight;
        public int requiredTileId;
        public int requiredOtherTileId;
    }

    [Serializable]
    public sealed class TutorialScript
    {
        public const int CurrentVersion = 1;
        public const string CompletionRewardId = "tutorial.complete";

        private static TutorialScript _active;

        public int version = CurrentVersion;
        public string completionRewardId = CompletionRewardId;
        public TutorialPuzzle puzzle = new TutorialPuzzle();
        public TutorialStep[] steps = Array.Empty<TutorialStep>();

        public static TutorialScript Active()
        {
            return _active ?? CreateDefault();
        }

        public static void SetActive(TutorialScript script)
        {
            _active = script != null && script.IsValid() ? script : null;
        }

        public static TutorialScript CreateDefault()
        {
            return new TutorialScript
            {
                version = CurrentVersion,
                completionRewardId = CompletionRewardId,
                puzzle = new TutorialPuzzle
                {
                    rowCounts = new[] { 1, 2 },
                    drawPileCount = 2,
                    drawCount = 1,
                    timerLengthSeconds = 180,
                    tiles = new[]
                    {
                        new TutorialTileSpec { shape = "star", state = TileState.Complete },
                        new TutorialTileSpec { shape = "heart", state = TileState.Left },
                        new TutorialTileSpec { shape = "heart", state = TileState.Right },
                        new TutorialTileSpec { shape = "club", state = TileState.Left },
                        new TutorialTileSpec { shape = "club", state = TileState.Right }
                    }
                },
                steps = new[]
                {
                    Step(
                        "welcome.objective",
                        "WELCOME TO THE SUMMIT",
                        "Clear the pyramid before time runs out. Beat the target score to climb."),
                    Step(
                        "rules.match",
                        "MATCH HALVES",
                        "Pair the same shape — a left half with a right half. Only uncovered tiles can be matched.",
                        highlight: TutorialHighlight.Board),
                    Step(
                        "play.match",
                        "MAKE A MATCH",
                        "Match the two free hearts.",
                        TutorialAction.Match,
                        TutorialHighlight.Board,
                        2,
                        3),
                    Step(
                        "rules.complete",
                        "WHOLE TILES",
                        "A complete tile is already a full shape. Clear it on its own when it is free.",
                        highlight: TutorialHighlight.Board),
                    Step(
                        "play.complete",
                        "CLEAR THE STAR",
                        "The star is free. Clear it.",
                        TutorialAction.ClearComplete,
                        TutorialHighlight.Board,
                        1),
                    Step(
                        "rules.draw",
                        "DRAW",
                        "When you need a new tile, draw from the pile. Drawing breaks your streak.",
                        highlight: TutorialHighlight.DrawPile),
                    Step(
                        "play.draw",
                        "DRAW A TILE",
                        "Draw from the pile.",
                        TutorialAction.Draw,
                        TutorialHighlight.DrawPile),
                    Step(
                        "rules.hold",
                        "HOLD",
                        "Park one tile in Hold to save it for a later match.",
                        highlight: TutorialHighlight.HoldSlot),
                    Step(
                        "tips.score",
                        "SCORE MORE",
                        "Chain matches without drawing to grow a streak. Avoid recycling the draw pile — it costs points. Clear the pyramid with time left for a big finish bonus.",
                        highlight: TutorialHighlight.Score),
                    Step(
                        "done",
                        "YOU'RE READY",
                        "Climb the map. You need a life to start a level. A failed climb costs a life. Daily is one puzzle per day.")
                }
            };
        }

        public static bool TryParse(string json, out TutorialScript script)
        {
            script = null;
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            var parsed = JsonUtility.FromJson<TutorialScript>(json);
            if (parsed == null || !parsed.IsValid())
            {
                return false;
            }

            parsed.steps ??= Array.Empty<TutorialStep>();
            parsed.completionRewardId = string.IsNullOrEmpty(parsed.completionRewardId)
                ? CompletionRewardId
                : parsed.completionRewardId;
            script = parsed;
            return true;
        }

        public TutorialStep StepAt(int index)
        {
            if (steps == null || index < 0 || index >= steps.Length)
            {
                return null;
            }

            return steps[index];
        }

        public GameRound CreateRound()
        {
            var config = CreateConfig();
            var order = new TileDef[puzzle.tiles.Length];
            for (var i = 0; i < puzzle.tiles.Length; i++)
            {
                var spec = puzzle.tiles[i];
                order[i] = new TileDef(spec.shape, spec.state);
            }

            return GameRound.CreateFromTileOrder(config, order);
        }

        public LevelDefinition CreateLevel()
        {
            var seconds = puzzle == null ? 180 : Math.Max(1, puzzle.timerLengthSeconds);
            return new LevelDefinition(
                0,
                "tutorial",
                seconds,
                1,
                1,
                1,
                0);
        }

        public GameConfig CreateConfig()
        {
            var rows = puzzle?.rowCounts == null || puzzle.rowCounts.Length == 0
                ? new[] { 1, 2 }
                : puzzle.rowCounts;
            return new GameConfig
            {
                Board = BoardLayout.Pyramid(rows),
                DrawPileCount = Math.Max(0, puzzle.drawPileCount),
                DrawCount = Math.Max(1, puzzle.drawCount),
                TimerLengthSeconds = Math.Max(1, puzzle.timerLengthSeconds),
                IncludeCompleteTiles = false,
                CompleteTileCount = 0,
                HoldEnabled = true,
                UndoEnabled = false
            };
        }

        public bool IsValid()
        {
            if (version < 1 || puzzle == null || puzzle.tiles == null || steps == null || steps.Length == 0)
            {
                return false;
            }

            var boardTiles = 0;
            if (puzzle.rowCounts == null || puzzle.rowCounts.Length == 0)
            {
                return false;
            }

            for (var i = 0; i < puzzle.rowCounts.Length; i++)
            {
                if (puzzle.rowCounts[i] <= 0)
                {
                    return false;
                }

                boardTiles += puzzle.rowCounts[i];
            }

            if (puzzle.drawPileCount < 0 || puzzle.drawCount < 1 || puzzle.timerLengthSeconds < 1)
            {
                return false;
            }

            if (puzzle.tiles.Length != boardTiles + puzzle.drawPileCount)
            {
                return false;
            }

            for (var i = 0; i < puzzle.tiles.Length; i++)
            {
                if (puzzle.tiles[i] == null || string.IsNullOrEmpty(puzzle.tiles[i].shape))
                {
                    return false;
                }
            }

            for (var i = 0; i < steps.Length; i++)
            {
                var step = steps[i];
                if (step == null || string.IsNullOrEmpty(step.id) || string.IsNullOrEmpty(step.title))
                {
                    return false;
                }

                for (var j = 0; j < i; j++)
                {
                    if (steps[j] != null && steps[j].id == step.id)
                    {
                        return false;
                    }
                }
            }

            return true;
        }

        private static TutorialStep Step(
            string id,
            string title,
            string body,
            TutorialAction action = TutorialAction.None,
            TutorialHighlight highlight = TutorialHighlight.None,
            int tileId = 0,
            int otherTileId = 0)
        {
            return new TutorialStep
            {
                id = id,
                title = title,
                body = body,
                requiredAction = action,
                highlight = highlight,
                requiredTileId = tileId,
                requiredOtherTileId = otherTileId
            };
        }
    }
}
