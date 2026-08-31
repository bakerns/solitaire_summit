using System;
using System.Collections.Generic;
using System.Linq;

namespace SolitaireSummit.Core
{
    public static class PuzzleDifficultyEvaluator
    {
        private const int MaxGreedyRedraws = 2;
        private const int TypicalRolloutCount = 12;
        private const int TypicalTopMoveCount = 4;
        private const double TypicalTemperature = 6.0;
        private const double TypicalImpulseDrawChance = 0.10;
        private const double HeuristicScoreWeight = 0.45;
        private const double FailRateScoreWeight = 0.55;
        private const int TypicalUndoBudget = 3;
        private const double TypicalSkipBestChance = 0.12;
        private const double TypicalHoldChance = 0.08;
        private const double SecondsPerUndo = 2.5;
        private const double SecondsPerHold = 2.0;
        private const int TypicalTimeBoostSeconds = 30;
        private const double SecondsPerMove = 3.0;
        private const double SecondsPerDraw = 1.0;
        private const double SecondsPerRedraw = 1.5;

        public static PuzzleDifficultyReport AnalyzeStandard(object seed)
        {
            return Analyze(GameConfig.Standard(), seed);
        }

        public static PuzzleDifficultyReport Analyze(GameConfig config, object seed)
        {
            config = config ?? GameConfig.Standard();
            var tileOrder = DeckBuilder.BuildDeck(
                seed,
                config.Shapes,
                config.TotalTileCount,
                config.IncludeCompleteTiles,
                config.CompleteTileCount);
            return AnalyzeTileOrder(config, tileOrder, seed);
        }

        public static PuzzleDifficultyReport AnalyzeTileOrder(GameConfig config, IReadOnlyList<TileDef> tileOrder, object seed = null)
        {
            config = config ?? GameConfig.Standard();
            if (tileOrder == null)
            {
                throw new ArgumentNullException(nameof(tileOrder));
            }

            if (tileOrder.Count < config.TotalTileCount)
            {
                throw new ArgumentException("Tile order does not contain enough tiles for the configured board and draw pile.", nameof(tileOrder));
            }

            var initialRound = GameRound.CreateFromTileOrder(config, tileOrder);
            var initialAvailableActions = CountAvailableActions(initialRound);
            var initiallyBlockedMatches = CountBlockedPotentialMatches(initialRound);
            var stockMatchDependencies = CountStockMatchDependencies(config, tileOrder);
            var deepBoardMatchDependencies = CountDeepBoardMatchDependencies(config, tileOrder);
            var skillSimulations = RunSkillSimulations(config, tileOrder);
            var typicalRollouts = RunTypicalRollouts(config, tileOrder, seed);
            var noviceSimulation = FindSimulation(skillSimulations, PlayerSkillProfile.Novice);
            var skilledSimulation = FindSimulation(skillSimulations, PlayerSkillProfile.Skilled);
            var bestSimulation = skillSimulations.OrderByDescending(sim => sim.EstimatedFinalScore).First();
            var scoreOpportunity = CalculateScoreOpportunity(config, bestSimulation);
            var stopDecisionPressure = CalculateStopDecisionPressure(config, skilledSimulation);
            var skillScoreGap = Math.Max(0, bestSimulation.EstimatedFinalScore - noviceSimulation.EstimatedFinalScore);
            var scoreCeiling = EstimateScoreCeiling(bestSimulation);
            var streakPotential = skillSimulations.Max(sim => sim.MaxStreak);
            var moveScarcity = CalculateMoveScarcity(skilledSimulation);
            var deadEndRisk = CalculateDeadEndRisk(config, skilledSimulation);
            var redrawSensitivity = CalculateRedrawSensitivity(skilledSimulation);
            var lookaheadGain = Math.Max(0, skilledSimulation.EstimatedFinalScore - FindSimulation(skillSimulations, PlayerSkillProfile.Balanced).EstimatedFinalScore);
            var score = CalculateScore(
                config,
                skilledSimulation,
                typicalRollouts.Standard,
                stopDecisionPressure,
                skillScoreGap,
                moveScarcity,
                deadEndRisk,
                redrawSensitivity,
                initialAvailableActions,
                initiallyBlockedMatches,
                stockMatchDependencies,
                deepBoardMatchDependencies);
            var peakScore = CalculateScore(
                config,
                skilledSimulation,
                typicalRollouts.Peak,
                stopDecisionPressure,
                skillScoreGap,
                moveScarcity,
                deadEndRisk,
                redrawSensitivity,
                initialAvailableActions,
                initiallyBlockedMatches,
                stockMatchDependencies,
                deepBoardMatchDependencies);
            var tier = TierForScore(score);
            var targetScore = EstimateTargetScore(config, score, skilledSimulation, bestSimulation, scoreOpportunity);
            var notes = BuildNotes(
                skilledSimulation,
                typicalRollouts.Standard,
                typicalRollouts.Peak,
                typicalRollouts.TimeBoostedStandard,
                stopDecisionPressure,
                skillScoreGap,
                moveScarcity,
                deadEndRisk,
                redrawSensitivity,
                streakPotential,
                lookaheadGain,
                initialAvailableActions,
                initiallyBlockedMatches,
                stockMatchDependencies,
                deepBoardMatchDependencies);

            return new PuzzleDifficultyReport(
                seed,
                score,
                peakScore,
                tier,
                skilledSimulation.Solved,
                skilledSimulation.Moves,
                skilledSimulation.Draws,
                skilledSimulation.Redraws,
                skilledSimulation.PyramidRemoved,
                config.Board.TotalTiles,
                skilledSimulation.ScoreBeforeFinal,
                skilledSimulation.EstimatedFinalScore,
                scoreOpportunity,
                stopDecisionPressure,
                noviceSimulation.EstimatedFinalScore,
                skilledSimulation.EstimatedFinalScore,
                bestSimulation.EstimatedFinalScore,
                skillScoreGap,
                scoreCeiling,
                streakPotential,
                moveScarcity,
                deadEndRisk,
                redrawSensitivity,
                lookaheadGain,
                skillSimulations,
                typicalRollouts.Standard,
                typicalRollouts.Peak,
                typicalRollouts.TimeBoostedStandard,
                typicalRollouts.TimeBoostedPeak,
                typicalRollouts.AverageUndos,
                initialAvailableActions,
                initiallyBlockedMatches,
                stockMatchDependencies,
                deepBoardMatchDependencies,
                targetScore,
                notes);
        }

        private static double CalculateScore(
            GameConfig config,
            PuzzleSkillSimulationReport simulation,
            PuzzleRolloutSummary typicalRollouts,
            double stopDecisionPressure,
            int skillScoreGap,
            double moveScarcity,
            double deadEndRisk,
            double redrawSensitivity,
            int initialAvailableActions,
            int initiallyBlockedMatches,
            int stockMatchDependencies,
            int deepBoardMatchDependencies)
        {
            var boardClearRate = config.Board.TotalTiles <= 0
                ? 0
                : simulation.PyramidRemoved / (double)config.Board.TotalTiles;
            var openingPressure = Clamp01((5.0 - initialAvailableActions) / 5.0);
            var blockedPressure = Clamp01((initiallyBlockedMatches - 88.0) / 12.0);
            var stockPressure = Clamp01((stockMatchDependencies - 14.0) / 16.0);
            var deepBoardPressure = Clamp01(deepBoardMatchDependencies / 12.0);
            var drawPressure = Clamp01(simulation.Draws / 24.0);
            var redrawPressure = Clamp01(simulation.Redraws / (double)MaxGreedyRedraws);

            var heuristicScore = 5.0;
            heuristicScore += openingPressure * 12.0;
            heuristicScore += blockedPressure * 10.0;
            heuristicScore += stockPressure * 13.0;
            heuristicScore += deepBoardPressure * 11.0;
            heuristicScore += drawPressure * 9.0;
            heuristicScore += redrawPressure * 7.0;
            heuristicScore += stopDecisionPressure * 14.0;
            heuristicScore += Clamp01(1.0 - boardClearRate) * 5.0;
            heuristicScore += Clamp01(skillScoreGap / 2500.0) * 8.0;
            heuristicScore += moveScarcity * 5.0;
            heuristicScore += deadEndRisk * 5.0;
            heuristicScore += redrawSensitivity * 4.0;

            var failScore = 10.0 + typicalRollouts.FailRate * 80.0;
            var score = heuristicScore * HeuristicScoreWeight + failScore * FailRateScoreWeight;
            return Math.Round(Math.Max(1.0, Math.Min(100.0, score)), 2);
        }

        private static double CalculateScoreOpportunity(GameConfig config, PuzzleSkillSimulationReport simulation)
        {
            var fullClearBenchmark = config.Scoring.CompletionBonus +
                                     config.Board.TotalTiles * config.Scoring.MatchPoints +
                                     config.TimerLengthSeconds * config.Scoring.TimeBonusMultiplier;
            if (fullClearBenchmark <= 0)
            {
                return 0;
            }

            return Math.Round(Clamp01(simulation.EstimatedFinalScore / (double)fullClearBenchmark), 3);
        }

        private static double CalculateStopDecisionPressure(GameConfig config, PuzzleSkillSimulationReport simulation)
        {
            if (simulation.Solved)
            {
                return 0;
            }

            var clearRate = config.Board.TotalTiles <= 0
                ? 0
                : simulation.PyramidRemoved / (double)config.Board.TotalTiles;
            var exhaustedPressure = simulation.TerminalAvailableActions == 0 ? 0.35 : 0.1;
            var redrawPressure = Clamp01(simulation.Redraws / (double)MaxGreedyRedraws) * 0.25;
            var progressPressure = clearRate >= 0.75 ? 0.15 : 0.3;
            return Math.Round(Clamp01(exhaustedPressure + redrawPressure + progressPressure), 3);
        }

        private static int EstimateScoreCeiling(PuzzleSkillSimulationReport bestSimulation)
        {
            var streakUpside = Math.Max(0, bestSimulation.MaxStreak - 3) * 75;
            return RoundToNearest(bestSimulation.EstimatedFinalScore + streakUpside, 25);
        }

        private static double CalculateMoveScarcity(PuzzleSkillSimulationReport simulation)
        {
            var decisions = Math.Max(1, simulation.Moves + simulation.Draws + simulation.Redraws);
            return Math.Round(Clamp01(simulation.ScarceDecisionCount / (double)decisions), 3);
        }

        private static double CalculateDeadEndRisk(GameConfig config, PuzzleSkillSimulationReport simulation)
        {
            if (simulation.Solved)
            {
                return 0;
            }

            var clearRate = config.Board.TotalTiles <= 0
                ? 0
                : simulation.PyramidRemoved / (double)config.Board.TotalTiles;
            var stallPressure = Clamp01(simulation.StallCount / 6.0);
            var progressPenalty = Clamp01(1.0 - clearRate);
            return Math.Round(Clamp01(stallPressure * 0.55 + progressPenalty * 0.45), 3);
        }

        private static double CalculateRedrawSensitivity(PuzzleSkillSimulationReport simulation)
        {
            var redrawPressure = Clamp01(simulation.Redraws / (double)MaxGreedyRedraws);
            var scorePressure = simulation.EstimatedFinalScore <= 0
                ? 0
                : Clamp01(simulation.ScoreBeforeFinal / (double)simulation.EstimatedFinalScore);
            return Math.Round(Clamp01(redrawPressure * 0.7 + scorePressure * 0.3), 3);
        }

        private static int EstimateTargetScore(
            GameConfig config,
            double difficultyScore,
            PuzzleSkillSimulationReport skilledSimulation,
            PuzzleSkillSimulationReport bestSimulation,
            double scoreOpportunity)
        {
            var opportunityScore = Math.Max(config.Scoring.MatchPoints, bestSimulation.EstimatedFinalScore);
            var anchorScore = Math.Max(config.Scoring.MatchPoints, skilledSimulation.EstimatedFinalScore);
            var difficultyPercent = Clamp01(difficultyScore / 100.0);
            var targetRatio = TargetRatioForDifficulty(difficultyScore);
            var bestWeight = 0.45 + difficultyPercent * 0.25;
            var blendedOpportunity = opportunityScore * bestWeight + anchorScore * (1.0 - bestWeight);
            var target = (int)Math.Round(blendedOpportunity * targetRatio + scoreOpportunity * 200.0);
            var ceiling = EstimateScoreCeiling(bestSimulation);
            if (ceiling > config.Scoring.MatchPoints)
            {
                target = Math.Min(target, MaximumTargetBelowCeiling(config, ceiling));
            }

            return RoundToNearest(Math.Max(config.Scoring.MatchPoints, target), 25);
        }

        private static double TargetRatioForDifficulty(double difficultyScore)
        {
            if (difficultyScore < 18.0)
            {
                return Lerp(0.66, 0.72, Clamp01(difficultyScore / 18.0));
            }

            if (difficultyScore < 34.0)
            {
                return Lerp(0.72, 0.80, Clamp01((difficultyScore - 18.0) / 16.0));
            }

            if (difficultyScore < 55.0)
            {
                return Lerp(0.82, 0.90, Clamp01((difficultyScore - 34.0) / 21.0));
            }

            if (difficultyScore < 76.0)
            {
                return Lerp(0.92, 1.0, Clamp01((difficultyScore - 55.0) / 21.0));
            }

            return Lerp(0.98, 1.03, Clamp01((difficultyScore - 76.0) / 24.0));
        }

        private static int MaximumTargetBelowCeiling(GameConfig config, int ceiling)
        {
            var reserve = Math.Max(150, Math.Max(config.Scoring.MatchPoints * 3, (int)Math.Round(ceiling * 0.08)));
            return Math.Max(config.Scoring.MatchPoints, ceiling - reserve);
        }

        public static PuzzleDifficultyTier TierForScore(double score)
        {
            if (score < 18)
            {
                return PuzzleDifficultyTier.Tutorial;
            }

            if (score < 34)
            {
                return PuzzleDifficultyTier.Easy;
            }

            if (score < 55)
            {
                return PuzzleDifficultyTier.Medium;
            }

            if (score < 76)
            {
                return PuzzleDifficultyTier.Hard;
            }

            return PuzzleDifficultyTier.Expert;
        }

        private static IReadOnlyList<string> BuildNotes(
            PuzzleSkillSimulationReport simulation,
            PuzzleRolloutSummary typicalRollouts,
            PuzzleRolloutSummary peakTypicalRollouts,
            PuzzleRolloutSummary timeBoostedTypicalRollouts,
            double stopDecisionPressure,
            int skillScoreGap,
            double moveScarcity,
            double deadEndRisk,
            double redrawSensitivity,
            int streakPotential,
            int lookaheadGain,
            int initialAvailableActions,
            int initiallyBlockedMatches,
            int stockMatchDependencies,
            int deepBoardMatchDependencies)
        {
            var notes = new List<string>();
            if (initialAvailableActions <= 2)
            {
                notes.Add("Low opening choice count.");
            }

            if (initiallyBlockedMatches >= 90)
            {
                notes.Add("Many pairs start blocked in the pyramid.");
            }

            if (stockMatchDependencies >= 20)
            {
                notes.Add("Many matches depend on draw-pile timing.");
            }

            if (deepBoardMatchDependencies >= 8)
            {
                notes.Add("Several matching partners are buried high in the pyramid.");
            }

            if (simulation.Redraws > 0)
            {
                notes.Add("Skilled simulation needed at least one recycle.");
            }

            if (moveScarcity >= 0.45)
            {
                notes.Add("Frequent low-choice decision states.");
            }

            if (deadEndRisk >= 0.65)
            {
                notes.Add("High stall/dead-end risk.");
            }

            if (redrawSensitivity >= 0.8)
            {
                notes.Add("Highly sensitive to redraw timing.");
            }

            if (streakPotential >= 6)
            {
                notes.Add("High streak-scoring potential.");
            }

            if (lookaheadGain >= 750)
            {
                notes.Add("Planning/lookahead materially improves score.");
            }

            if (skillScoreGap >= 1000)
            {
                notes.Add("High skill-expression gap between novice and skilled play.");
            }

            if (peakTypicalRollouts.TimeoutRate >= 0.5 &&
                peakTypicalRollouts.TimeoutRate > typicalRollouts.TimeoutRate)
            {
                notes.Add("Typical rollouts often ran out of time on the peak 180s clock.");
            }
            else if (typicalRollouts.TimeoutRate >= 0.5)
            {
                notes.Add("Typical rollouts often ran out of time.");
            }
            else if (typicalRollouts.FailRate >= 0.5)
            {
                notes.Add("Typical rollouts often stalled before a full clear.");
            }

            if (typicalRollouts.FailRate - timeBoostedTypicalRollouts.FailRate >= 0.25)
            {
                notes.Add("A time boost would recover many typical failures.");
            }

            if (!simulation.Solved)
            {
                notes.Add(stopDecisionPressure >= 0.75
                    ? "High end-game stop decision pressure."
                    : "Skilled simulation ended before full clearance.");
            }

            if (notes.Count == 0)
            {
                notes.Add("No major early difficulty flags.");
            }

            return notes;
        }

        private static int CountAvailableActions(GameRound round)
        {
            if (round.IsBoardCleared())
            {
                return 0;
            }

            var tiles = round.Tiles.Where(tile => !tile.IsRemoved).ToList();
            var actions = tiles.Count(tile => tile.Definition.State == TileState.Complete && !round.IsBlocked(tile.Id));
            for (var i = 0; i < tiles.Count; i++)
            {
                for (var j = 0; j < tiles.Count; j++)
                {
                    if (round.IsValidMatchTarget(tiles[i].Id, tiles[j].Id))
                    {
                        actions++;
                    }
                }
            }

            return actions;
        }

        private static int CountBlockedPotentialMatches(GameRound round)
        {
            var tiles = round.Tiles.Where(tile => !tile.IsRemoved && tile.Definition.State != TileState.Complete).ToList();
            var blocked = 0;
            for (var i = 0; i < tiles.Count; i++)
            {
                for (var j = i + 1; j < tiles.Count; j++)
                {
                    if (!round.CanMatch(tiles[i].Id, tiles[j].Id))
                    {
                        continue;
                    }

                    if (round.IsBlocked(tiles[i].Id) || round.IsBlocked(tiles[j].Id))
                    {
                        blocked++;
                    }
                }
            }

            return blocked;
        }

        private static int CountStockMatchDependencies(GameConfig config, IReadOnlyList<TileDef> tileOrder)
        {
            var dependencies = 0;
            for (var boardSlot = 0; boardSlot < config.Board.TotalTiles; boardSlot++)
            {
                var boardTile = tileOrder[boardSlot];
                if (boardTile.State == TileState.Complete)
                {
                    continue;
                }

                if (HasMatchingTileInStock(config, tileOrder, boardTile))
                {
                    dependencies++;
                }
            }

            return dependencies;
        }

        private static int CountDeepBoardMatchDependencies(GameConfig config, IReadOnlyList<TileDef> tileOrder)
        {
            var count = 0;
            for (var slot = 0; slot < config.Board.TotalTiles; slot++)
            {
                var tile = tileOrder[slot];
                if (tile.State == TileState.Complete)
                {
                    continue;
                }

                var (row, _) = config.Board.RowCol(slot);
                var depth = config.Board.RowCount - row - 1;
                if (depth < 3)
                {
                    continue;
                }

                if (HasMatchingTileInBoard(config, tileOrder, tile))
                {
                    count++;
                }
            }

            return count;
        }

        private static bool HasMatchingTileInStock(GameConfig config, IReadOnlyList<TileDef> tileOrder, TileDef tile)
        {
            for (var i = config.Board.TotalTiles; i < config.TotalTileCount; i++)
            {
                if (IsMatchingDefinition(tile, tileOrder[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool HasMatchingTileInBoard(GameConfig config, IReadOnlyList<TileDef> tileOrder, TileDef tile)
        {
            for (var i = 0; i < config.Board.TotalTiles; i++)
            {
                if (IsMatchingDefinition(tile, tileOrder[i]))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool IsMatchingDefinition(TileDef first, TileDef second)
        {
            return first.ShapeType == second.ShapeType &&
                   first.State != TileState.Complete &&
                   second.State != TileState.Complete &&
                   first.State != second.State;
        }

        private static IReadOnlyList<PuzzleSkillSimulationReport> RunSkillSimulations(GameConfig config, IReadOnlyList<TileDef> tileOrder)
        {
            return new[]
            {
                RunSimulation(config, tileOrder, PlayerSkillProfile.Novice),
                RunSimulation(config, tileOrder, PlayerSkillProfile.Balanced),
                RunSimulation(config, tileOrder, PlayerSkillProfile.Skilled),
                RunSimulation(config, tileOrder, PlayerSkillProfile.ScoreChaser)
            };
        }

        private static PuzzleSkillSimulationReport FindSimulation(
            IReadOnlyList<PuzzleSkillSimulationReport> simulations,
            PlayerSkillProfile profile)
        {
            for (var i = 0; i < simulations.Count; i++)
            {
                if (simulations[i].Profile == profile)
                {
                    return simulations[i];
                }
            }

            throw new InvalidOperationException("Missing simulation profile: " + profile + ".");
        }

        private static DualTypicalRollouts RunTypicalRollouts(
            GameConfig config,
            IReadOnlyList<TileDef> tileOrder,
            object seed)
        {
            var rng = new LcgRng(MixRolloutSeed(seed, tileOrder));
            var results = new TypicalRolloutResult[TypicalRolloutCount];
            for (var i = 0; i < TypicalRolloutCount; i++)
            {
                results[i] = RunTypicalRollout(config, tileOrder, rng);
            }

            var standardTimer = Math.Max(0, config.TimerLengthSeconds);
            var peakTimer = Math.Min(standardTimer, LevelProgressionCurve.PeakTimeLimitSeconds);
            var undoTotal = 0;
            for (var i = 0; i < results.Length; i++)
            {
                undoTotal += results[i].UndosUsed;
            }

            return new DualTypicalRollouts(
                SummarizeTypicalRollouts(results, standardTimer),
                SummarizeTypicalRollouts(results, peakTimer),
                SummarizeTypicalRollouts(results, standardTimer + TypicalTimeBoostSeconds),
                SummarizeTypicalRollouts(results, peakTimer + TypicalTimeBoostSeconds),
                results.Length <= 0 ? 0 : undoTotal / (double)results.Length);
        }

        private static PuzzleRolloutSummary SummarizeTypicalRollouts(
            TypicalRolloutResult[] results,
            int timerLimit)
        {
            var scores = new int[results.Length];
            var clearedCount = 0;
            var timedOutCount = 0;
            for (var i = 0; i < results.Length; i++)
            {
                var result = results[i];
                var clearedInTime = result.Cleared && result.SpentSeconds <= timerLimit;
                scores[i] = result.Score;
                if (clearedInTime)
                {
                    clearedCount++;
                }

                if (!clearedInTime && result.SpentSeconds >= timerLimit)
                {
                    timedOutCount++;
                }
            }

            Array.Sort(scores);
            return new PuzzleRolloutSummary(
                results.Length,
                clearedCount,
                timedOutCount,
                Percentile(scores, 0.5),
                Percentile(scores, 0.1));
        }

        private static TypicalRolloutResult RunTypicalRollout(
            GameConfig config,
            IReadOnlyList<TileDef> tileOrder,
            LcgRng rng)
        {
            var round = GameRound.CreateFromTileOrder(config, tileOrder);
            round.AutoFinalizeOnClear = false;
            var moves = 0;
            var draws = 0;
            var redraws = 0;
            var undosUsed = 0;
            var safety = 0;
            var spent = 0.0;
            var timedOut = false;
            var abortLimit = Math.Max(0, config.TimerLengthSeconds) + TypicalTimeBoostSeconds;

            while (!round.IsBoardCleared() && safety++ < 500)
            {
                if (spent >= abortLimit)
                {
                    timedOut = true;
                    break;
                }

                var availableActions = CountAvailableActions(round);
                if (availableActions > 0 &&
                    round.StockPile.Count > 0 &&
                    rng.NextFloat() < TypicalImpulseDrawChance)
                {
                    round.Draw();
                    draws++;
                    spent += SecondsPerDraw;
                    continue;
                }

                if (TryTypicalHold(round, rng))
                {
                    spent += SecondsPerHold;
                    continue;
                }

                if (TryTypicalMove(round, rng, abortLimit, ref moves, ref undosUsed, ref spent))
                {
                    continue;
                }

                if (round.StockPile.Count > 0)
                {
                    round.Draw();
                    draws++;
                    spent += SecondsPerDraw;
                    continue;
                }

                if (round.WastePile.Count > 0 && redraws < MaxGreedyRedraws)
                {
                    round.Draw();
                    redraws++;
                    spent += SecondsPerRedraw;
                    continue;
                }

                break;
            }

            if (!round.IsBoardCleared() && spent >= abortLimit)
            {
                timedOut = true;
            }

            var remaining = Math.Max(0.0, Math.Max(0, config.TimerLengthSeconds) - spent);
            round.FinalizeScore(remaining);
            return new TypicalRolloutResult(round.IsBoardCleared(), timedOut, round.Scoring.Score, spent, undosUsed);
        }

        private static bool TryTypicalHold(GameRound round, LcgRng rng)
        {
            if (!round.Config.HoldEnabled ||
                round.HoldTileId.HasValue ||
                rng.NextFloat() >= TypicalHoldChance)
            {
                return false;
            }

            var tileId = ChooseHoldTile(round);
            return tileId.HasValue && round.StoreHold(tileId.Value).Success;
        }

        private static int? ChooseHoldTile(GameRound round)
        {
            int? fallback = null;
            foreach (var move in EnumerateMoves(round))
            {
                if (IsHoldableBoardTile(round, move.FirstTileId))
                {
                    return move.FirstTileId;
                }

                if (move.SecondTileId.HasValue && IsHoldableBoardTile(round, move.SecondTileId.Value))
                {
                    return move.SecondTileId.Value;
                }
            }

            for (var i = 0; i < round.Tiles.Count; i++)
            {
                var tile = round.Tiles[i];
                if (IsHoldableBoardTile(round, tile.Id))
                {
                    fallback = tile.Id;
                    break;
                }
            }

            return fallback;
        }

        private static bool IsHoldableBoardTile(GameRound round, int tileId)
        {
            var tile = round.GetTile(tileId);
            return tile != null &&
                   tile.BoardSlot.HasValue &&
                   !tile.IsRemoved &&
                   !tile.InHold &&
                   tile.Definition.State != TileState.Complete &&
                   !round.IsBlocked(tileId);
        }

        private static bool TryTypicalMove(
            GameRound round,
            LcgRng rng,
            double abortLimit,
            ref int moves,
            ref int undosUsed,
            ref double spent)
        {
            var taboo = new HashSet<int>();
            for (var attempt = 0; attempt < TypicalUndoBudget + 1; attempt++)
            {
                if (spent >= abortLimit)
                {
                    return true;
                }

                var skipBest = rng.NextFloat() < TypicalSkipBestChance;
                var move = SampleTypicalMove(round, rng, skipBest, taboo);
                if (!move.HasValue)
                {
                    if (taboo.Count == 0)
                    {
                        return false;
                    }

                    taboo.Clear();
                    continue;
                }

                var selected = move.Value;
                var result = selected.SecondTileId.HasValue
                    ? round.Match(selected.FirstTileId, selected.SecondTileId.Value)
                    : round.ClearComplete(selected.FirstTileId);
                if (!result.Success)
                {
                    taboo.Add(MoveKey(selected));
                    continue;
                }

                moves++;
                spent += SecondsPerMove;
                if (round.IsBoardCleared() || spent >= abortLimit)
                {
                    return true;
                }

                if (!IsImmediateBrick(round) ||
                    undosUsed >= TypicalUndoBudget ||
                    !round.CanUndo)
                {
                    return true;
                }

                if (!round.Undo())
                {
                    return true;
                }

                moves--;
                undosUsed++;
                spent += SecondsPerUndo;
                taboo.Add(MoveKey(selected));
            }

            return false;
        }

        private static bool IsImmediateBrick(GameRound round)
        {
            return CountAvailableActions(round) == 0 && round.StockPile.Count == 0;
        }

        private static CandidateMove? SampleTypicalMove(
            GameRound round,
            LcgRng rng,
            bool skipBest,
            HashSet<int> taboo)
        {
            var scored = new List<ScoredMove>();
            foreach (var move in EnumerateMoves(round))
            {
                if (taboo != null && taboo.Contains(MoveKey(move)))
                {
                    continue;
                }

                scored.Add(new ScoredMove(move, ScoreTypicalMove(round, move)));
            }

            if (scored.Count == 0)
            {
                return null;
            }

            scored.Sort(CompareScoredMoves);
            var start = skipBest && scored.Count > 1 ? 1 : 0;
            var take = Math.Min(TypicalTopMoveCount, scored.Count - start);
            if (take <= 0)
            {
                return scored[0].Move;
            }

            var maxScore = scored[start].Score;
            var weightSum = 0.0;
            var weights = new double[take];
            for (var i = 0; i < take; i++)
            {
                weights[i] = Math.Exp((scored[start + i].Score - maxScore) / TypicalTemperature);
                weightSum += weights[i];
            }

            var pick = rng.NextFloat() * weightSum;
            var cumulative = 0.0;
            for (var i = 0; i < take; i++)
            {
                cumulative += weights[i];
                if (pick <= cumulative || i == take - 1)
                {
                    return scored[start + i].Move;
                }
            }

            return scored[start].Move;
        }

        private static int MoveKey(CandidateMove move)
        {
            if (!move.SecondTileId.HasValue)
            {
                return move.FirstTileId;
            }

            var first = Math.Min(move.FirstTileId, move.SecondTileId.Value);
            var second = Math.Max(move.FirstTileId, move.SecondTileId.Value);
            return first * 1000 + second;
        }

        private static int CompareScoredMoves(ScoredMove left, ScoredMove right)
        {
            var scoreCompare = right.Score.CompareTo(left.Score);
            if (scoreCompare != 0)
            {
                return scoreCompare;
            }

            return left.Move.SortKey.CompareTo(right.Move.SortKey);
        }

        private static long MixRolloutSeed(object seed, IReadOnlyList<TileDef> tileOrder)
        {
            long mixed;
            if (seed != null)
            {
                mixed = LcgRng.NormalizeSeed(seed);
            }
            else
            {
                mixed = 1;
                if (tileOrder != null)
                {
                    for (var i = 0; i < tileOrder.Count; i++)
                    {
                        var tile = tileOrder[i];
                        mixed = MixString(mixed, tile.ShapeType);
                        mixed = unchecked(mixed * 397) ^ (int)tile.State;
                    }
                }
            }

            mixed = unchecked(mixed * 1103515245L + 987654321L);
            if (mixed <= 0)
            {
                mixed = Math.Abs(mixed - 1);
            }

            return mixed == 0 ? 1 : mixed;
        }

        private static long MixString(long mixed, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return mixed;
            }

            for (var i = 0; i < value.Length; i++)
            {
                mixed = unchecked(mixed * 397) ^ value[i];
            }

            return mixed;
        }

        private static int Percentile(int[] sortedAscending, double percentile)
        {
            if (sortedAscending == null || sortedAscending.Length == 0)
            {
                return 0;
            }

            var index = (int)Math.Round(Clamp01(percentile) * (sortedAscending.Length - 1));
            return sortedAscending[index];
        }

        private static PuzzleSkillSimulationReport RunSimulation(
            GameConfig config,
            IReadOnlyList<TileDef> tileOrder,
            PlayerSkillProfile profile)
        {
            var round = GameRound.CreateFromTileOrder(config, tileOrder);
            round.AutoFinalizeOnClear = false;
            var moves = 0;
            var draws = 0;
            var redraws = 0;
            var safety = 0;
            var maxStreak = 0;
            var scarceDecisionCount = 0;
            var stallCount = 0;

            while (!round.IsBoardCleared() && safety++ < 500)
            {
                var availableActions = CountAvailableActions(round);
                if (availableActions <= 1)
                {
                    scarceDecisionCount++;
                }

                if (availableActions == 0)
                {
                    stallCount++;
                }

                if (TryProfileMove(round, profile, ref moves))
                {
                    maxStreak = Math.Max(maxStreak, round.Scoring.Streak);
                    continue;
                }

                if (round.StockPile.Count > 0)
                {
                    round.Draw();
                    draws++;
                    continue;
                }

                if (round.WastePile.Count > 0 && redraws < MaxGreedyRedraws)
                {
                    round.Draw();
                    redraws++;
                    continue;
                }

                break;
            }

            var scoreBeforeFinal = round.Scoring.Score;
            var terminalAvailableActions = CountAvailableActions(round);
            var estimatedRemainingSeconds = EstimateRemainingSeconds(config, moves, draws, redraws);
            round.FinalizeScore(estimatedRemainingSeconds);

            return new PuzzleSkillSimulationReport(
                profile,
                round.IsBoardCleared(),
                moves,
                draws,
                redraws,
                round.PyramidRemovedCount,
                config.Board.TotalTiles,
                scoreBeforeFinal,
                round.Scoring.Score,
                terminalAvailableActions,
                maxStreak,
                scarceDecisionCount,
                stallCount);
        }

        private static bool TryProfileMove(GameRound round, PlayerSkillProfile profile, ref int moves)
        {
            var bestMove = FindBestMove(round, profile);
            if (!bestMove.HasValue)
            {
                return false;
            }

            var move = bestMove.Value;
            var result = move.SecondTileId.HasValue
                ? round.Match(move.FirstTileId, move.SecondTileId.Value)
                : round.ClearComplete(move.FirstTileId);
            if (!result.Success)
            {
                return false;
            }

            moves++;
            return true;
        }

        private static CandidateMove? FindBestMove(GameRound round, PlayerSkillProfile profile)
        {
            CandidateMove? best = null;
            var bestScore = double.NegativeInfinity;
            foreach (var move in EnumerateMoves(round))
            {
                var score = ScoreMove(round, move, profile);
                if (!best.HasValue || score > bestScore || (Math.Abs(score - bestScore) < 0.001 && move.SortKey < best.Value.SortKey))
                {
                    best = move;
                    bestScore = score;
                }
            }

            return best;
        }

        private static IEnumerable<CandidateMove> EnumerateMoves(GameRound round)
        {
            if (round.IsBoardCleared())
            {
                yield break;
            }

            var tiles = round.Tiles.Where(tile => !tile.IsRemoved).ToList();
            foreach (var tile in tiles)
            {
                if (tile.Definition.State == TileState.Complete && !round.IsBlocked(tile.Id))
                {
                    yield return new CandidateMove(tile.Id, null, tile.Id);
                }
            }

            foreach (var first in tiles.Where(tile => tile.Definition.State != TileState.Complete))
            {
                foreach (var second in tiles.Where(tile => tile.Id != first.Id && tile.Definition.State != TileState.Complete))
                {
                    if (round.IsValidMatchTarget(first.Id, second.Id))
                    {
                        yield return new CandidateMove(first.Id, second.Id, first.Id * 100 + second.Id);
                    }
                }
            }
        }

        private static double ScoreTypicalMove(GameRound round, CandidateMove move)
        {
            var first = round.GetTile(move.FirstTileId);
            var second = move.SecondTileId.HasValue ? round.GetTile(move.SecondTileId.Value) : null;
            var removesBoard = BoardDepth(round, first) >= 0 ? 1 : 0;
            removesBoard += second != null && BoardDepth(round, second) >= 0 ? 1 : 0;
            var deepestBoardDepth = Math.Max(BoardDepth(round, first), second != null ? BoardDepth(round, second) : -1);
            var clearsComplete = second == null ? 1 : 0;
            var usesWaste = IsWasteTile(round, first) || (second != null && IsWasteTile(round, second)) ? 1 : 0;
            var partialTarget = second != null && round.IsPartiallyExposedForMatch(second.Id) ? 1 : 0;
            var visibleUnlocks = EstimateVisibleUnlocks(round, move);
            return 100.0 +
                   removesBoard * 8.0 +
                   deepestBoardDepth * 4.0 +
                   clearsComplete * 6.0 +
                   visibleUnlocks * 5.0 +
                   partialTarget * 3.0 +
                   usesWaste * 1.0;
        }

        private static double ScoreMove(GameRound round, CandidateMove move, PlayerSkillProfile profile)
        {
            var first = round.GetTile(move.FirstTileId);
            var second = move.SecondTileId.HasValue ? round.GetTile(move.SecondTileId.Value) : null;
            var removesBoard = BoardDepth(round, first) >= 0 ? 1 : 0;
            removesBoard += second != null && BoardDepth(round, second) >= 0 ? 1 : 0;
            var deepestBoardDepth = Math.Max(BoardDepth(round, first), second != null ? BoardDepth(round, second) : -1);
            var clearsComplete = second == null ? 1 : 0;
            var usesWaste = IsWasteTile(round, first) || (second != null && IsWasteTile(round, second)) ? 1 : 0;
            var partialTarget = second != null && round.IsPartiallyExposedForMatch(second.Id) ? 1 : 0;
            var unlocks = EstimateUnlocks(round, move);
            var streakValue = round.Scoring.Streak + 1;

            switch (profile)
            {
                case PlayerSkillProfile.Novice:
                    return 100.0 + clearsComplete * 12.0 + usesWaste * 4.0 + removesBoard * 2.0 - move.SortKey * 0.0001;
                case PlayerSkillProfile.Balanced:
                    return 100.0 + removesBoard * 8.0 + deepestBoardDepth * 4.0 + clearsComplete * 6.0 + unlocks * 5.0 + partialTarget * 3.0 + usesWaste * 1.0;
                case PlayerSkillProfile.Skilled:
                    return 100.0 + removesBoard * 10.0 + deepestBoardDepth * 6.0 + unlocks * 8.0 + partialTarget * 5.0 + streakValue * 4.0 + LookaheadValue(round, move, profile) * 0.42 - usesWaste * 0.5;
                case PlayerSkillProfile.ScoreChaser:
                    return 100.0 + streakValue * 12.0 + removesBoard * 6.0 + deepestBoardDepth * 3.0 + unlocks * 3.0 + partialTarget * 2.0 + LookaheadValue(round, move, profile) * 0.25;
                default:
                    return 0.0;
            }
        }

        private static double LookaheadValue(GameRound round, CandidateMove move, PlayerSkillProfile profile)
        {
            if (!round.Config.UndoEnabled)
            {
                return 0.0;
            }

            var scoreBefore = round.Scoring.Score;
            var result = move.SecondTileId.HasValue
                ? round.Match(move.FirstTileId, move.SecondTileId.Value)
                : round.ClearComplete(move.FirstTileId);
            if (!result.Success)
            {
                return 0.0;
            }

            var nextBest = 0.0;
            foreach (var nextMove in EnumerateMoves(round))
            {
                nextBest = Math.Max(nextBest, ScoreMoveWithoutLookahead(round, nextMove, profile));
            }

            var gained = Math.Max(0, round.Scoring.Score - scoreBefore);
            round.Undo();
            return gained * 0.12 + nextBest * 0.35;
        }

        private static double ScoreMoveWithoutLookahead(GameRound round, CandidateMove move, PlayerSkillProfile profile)
        {
            var first = round.GetTile(move.FirstTileId);
            var second = move.SecondTileId.HasValue ? round.GetTile(move.SecondTileId.Value) : null;
            var removesBoard = BoardDepth(round, first) >= 0 ? 1 : 0;
            removesBoard += second != null && BoardDepth(round, second) >= 0 ? 1 : 0;
            var deepestBoardDepth = Math.Max(BoardDepth(round, first), second != null ? BoardDepth(round, second) : -1);
            var clearsComplete = second == null ? 1 : 0;
            var usesWaste = IsWasteTile(round, first) || (second != null && IsWasteTile(round, second)) ? 1 : 0;
            var partialTarget = second != null && round.IsPartiallyExposedForMatch(second.Id) ? 1 : 0;
            var unlocks = EstimateUnlocks(round, move);
            var streakValue = round.Scoring.Streak + 1;

            switch (profile)
            {
                case PlayerSkillProfile.ScoreChaser:
                    return 100.0 + streakValue * 12.0 + removesBoard * 6.0 + deepestBoardDepth * 3.0 + unlocks * 3.0 + partialTarget * 2.0;
                default:
                    return 100.0 + removesBoard * 10.0 + deepestBoardDepth * 6.0 + unlocks * 8.0 + partialTarget * 5.0 + streakValue * 4.0 - usesWaste * 0.5;
            }
        }

        private static int EstimateUnlocks(GameRound round, CandidateMove move)
        {
            var unlocks = 0;
            unlocks += EstimateUnlocksForTile(round, move.FirstTileId);
            if (move.SecondTileId.HasValue)
            {
                unlocks += EstimateUnlocksForTile(round, move.SecondTileId.Value);
            }

            return unlocks;
        }

        private static int EstimateVisibleUnlocks(GameRound round, CandidateMove move)
        {
            var unlocks = 0;
            unlocks += EstimateVisibleUnlocksForTile(round, move.FirstTileId);
            if (move.SecondTileId.HasValue)
            {
                unlocks += EstimateVisibleUnlocksForTile(round, move.SecondTileId.Value);
            }

            return unlocks;
        }

        private static int EstimateVisibleUnlocksForTile(GameRound round, int tileId)
        {
            var tile = round.GetTile(tileId);
            if (tile == null || !tile.BoardSlot.HasValue)
            {
                return 0;
            }

            var slot = tile.BoardSlot.Value;
            var obviousCover = 0;
            var visibleFrees = 0;
            for (var i = 0; i < round.Board.CoveredBySlots.Count; i++)
            {
                var coveringSlots = round.Board.CoveredBySlots[i];
                var thisCovers = false;
                for (var c = 0; c < coveringSlots.Length; c++)
                {
                    if (coveringSlots[c] == slot)
                    {
                        thisCovers = true;
                        break;
                    }
                }

                if (!thisCovers)
                {
                    continue;
                }

                obviousCover = 1;
                var coverInfo = round.GetCoverInfoForSlot(i);
                if (coverInfo.Count != 1 || coverInfo.SingleCoveringTileId != tileId)
                {
                    continue;
                }

                var buriedId = round.GetBoardTileAt(i);
                if (buriedId.HasValue && round.IsPartiallyExposedForMatch(buriedId.Value))
                {
                    visibleFrees++;
                }
            }

            return obviousCover + visibleFrees;
        }

        private static int EstimateUnlocksForTile(GameRound round, int tileId)
        {
            var tile = round.GetTile(tileId);
            if (tile == null || !tile.BoardSlot.HasValue)
            {
                return 0;
            }

            var slot = tile.BoardSlot.Value;
            var unlocks = 0;
            for (var i = 0; i < round.Board.CoveredBySlots.Count; i++)
            {
                var coverInfo = round.GetCoverInfoForSlot(i);
                if (coverInfo.Count == 1 && coverInfo.SingleCoveringTileId == tileId)
                {
                    unlocks++;
                }
            }

            return unlocks + (round.Board.CoveredBySlots[slot].Length == 0 ? 0 : 1);
        }

        private static bool IsWasteTile(GameRound round, TileInstance tile)
        {
            return tile != null && round.WastePile.Contains(tile.Id);
        }

        private static int BoardDepth(GameRound round, TileInstance tile)
        {
            if (!tile.BoardSlot.HasValue)
            {
                return -1;
            }

            var (row, _) = round.Board.RowCol(tile.BoardSlot.Value);
            return round.Board.RowCount - row - 1;
        }

        private static int RoundToNearest(int value, int interval)
        {
            if (interval <= 0)
            {
                return value;
            }

            return (int)(Math.Round(value / (double)interval) * interval);
        }

        private static double EstimateRemainingSeconds(GameConfig config, int moves, int draws, int redraws)
        {
            var spent = moves * SecondsPerMove + draws * SecondsPerDraw + redraws * SecondsPerRedraw;
            return Math.Max(0.0, config.TimerLengthSeconds - spent);
        }

        private static double Clamp01(double value)
        {
            return Math.Max(0.0, Math.Min(1.0, value));
        }

        private static double Lerp(double start, double end, double t)
        {
            return start + (end - start) * Clamp01(t);
        }

        private readonly struct CandidateMove
        {
            public CandidateMove(int firstTileId, int? secondTileId, int sortKey)
            {
                FirstTileId = firstTileId;
                SecondTileId = secondTileId;
                SortKey = sortKey;
            }

            public int FirstTileId { get; }
            public int? SecondTileId { get; }
            public int SortKey { get; }
        }

        private readonly struct ScoredMove
        {
            public ScoredMove(CandidateMove move, double score)
            {
                Move = move;
                Score = score;
            }

            public CandidateMove Move { get; }
            public double Score { get; }
        }

        private readonly struct DualTypicalRollouts
        {
            public DualTypicalRollouts(
                PuzzleRolloutSummary standard,
                PuzzleRolloutSummary peak,
                PuzzleRolloutSummary timeBoostedStandard,
                PuzzleRolloutSummary timeBoostedPeak,
                double averageUndos)
            {
                Standard = standard;
                Peak = peak;
                TimeBoostedStandard = timeBoostedStandard;
                TimeBoostedPeak = timeBoostedPeak;
                AverageUndos = averageUndos;
            }

            public PuzzleRolloutSummary Standard { get; }
            public PuzzleRolloutSummary Peak { get; }
            public PuzzleRolloutSummary TimeBoostedStandard { get; }
            public PuzzleRolloutSummary TimeBoostedPeak { get; }
            public double AverageUndos { get; }
        }

        private readonly struct TypicalRolloutResult
        {
            public TypicalRolloutResult(bool cleared, bool timedOut, int score, double spentSeconds, int undosUsed)
            {
                Cleared = cleared;
                TimedOut = timedOut;
                Score = score;
                SpentSeconds = spentSeconds;
                UndosUsed = undosUsed;
            }

            public bool Cleared { get; }
            public bool TimedOut { get; }
            public int Score { get; }
            public double SpentSeconds { get; }
            public int UndosUsed { get; }
        }
    }
}
