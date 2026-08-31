using System.Collections.Generic;

namespace SolitaireSummit.Core
{
    public sealed class PuzzleDifficultyReport
    {
        public PuzzleDifficultyReport(
            object seed,
            double difficultyScore,
            double peakDifficultyScore,
            PuzzleDifficultyTier tier,
            bool greedySolved,
            int greedyMoves,
            int greedyDraws,
            int greedyRedraws,
            int greedyPyramidRemoved,
            int totalPyramidTiles,
            int greedyScoreBeforeFinal,
            int estimatedFinalScore,
            double scoreOpportunity,
            double stopDecisionPressure,
            int noviceEstimatedScore,
            int skilledEstimatedScore,
            int bestEstimatedScore,
            int skillScoreGap,
            int scoreCeilingEstimate,
            int streakPotential,
            double moveScarcity,
            double deadEndRisk,
            double redrawSensitivity,
            int lookaheadGain,
            IReadOnlyList<PuzzleSkillSimulationReport> skillSimulations,
            PuzzleRolloutSummary typicalRollouts,
            PuzzleRolloutSummary peakTypicalRollouts,
            PuzzleRolloutSummary timeBoostedTypicalRollouts,
            PuzzleRolloutSummary timeBoostedPeakTypicalRollouts,
            double typicalAverageUndos,
            int initialAvailableActions,
            int initiallyBlockedMatches,
            int stockMatchDependencies,
            int deepBoardMatchDependencies,
            int estimatedTargetScore,
            IReadOnlyList<string> notes)
        {
            Seed = seed;
            DifficultyScore = difficultyScore;
            PeakDifficultyScore = peakDifficultyScore;
            Tier = tier;
            GreedySolved = greedySolved;
            GreedyMoves = greedyMoves;
            GreedyDraws = greedyDraws;
            GreedyRedraws = greedyRedraws;
            GreedyPyramidRemoved = greedyPyramidRemoved;
            TotalPyramidTiles = totalPyramidTiles;
            GreedyScoreBeforeFinal = greedyScoreBeforeFinal;
            EstimatedFinalScore = estimatedFinalScore;
            ScoreOpportunity = scoreOpportunity;
            StopDecisionPressure = stopDecisionPressure;
            NoviceEstimatedScore = noviceEstimatedScore;
            SkilledEstimatedScore = skilledEstimatedScore;
            BestEstimatedScore = bestEstimatedScore;
            SkillScoreGap = skillScoreGap;
            ScoreCeilingEstimate = scoreCeilingEstimate;
            StreakPotential = streakPotential;
            MoveScarcity = moveScarcity;
            DeadEndRisk = deadEndRisk;
            RedrawSensitivity = redrawSensitivity;
            LookaheadGain = lookaheadGain;
            SkillSimulations = skillSimulations;
            TypicalRollouts = typicalRollouts;
            PeakTypicalRollouts = peakTypicalRollouts;
            TimeBoostedTypicalRollouts = timeBoostedTypicalRollouts;
            TimeBoostedPeakTypicalRollouts = timeBoostedPeakTypicalRollouts;
            TypicalAverageUndos = typicalAverageUndos;
            InitialAvailableActions = initialAvailableActions;
            InitiallyBlockedMatches = initiallyBlockedMatches;
            StockMatchDependencies = stockMatchDependencies;
            DeepBoardMatchDependencies = deepBoardMatchDependencies;
            EstimatedTargetScore = estimatedTargetScore;
            Notes = notes;
        }

        public object Seed { get; }
        public double DifficultyScore { get; }
        public double PeakDifficultyScore { get; }
        public PuzzleDifficultyTier Tier { get; }
        public bool GreedySolved { get; }
        public int GreedyMoves { get; }
        public int GreedyDraws { get; }
        public int GreedyRedraws { get; }
        public int GreedyPyramidRemoved { get; }
        public int TotalPyramidTiles { get; }
        public double GreedyPyramidClearRate => TotalPyramidTiles <= 0 ? 0 : GreedyPyramidRemoved / (double)TotalPyramidTiles;
        public int GreedyScoreBeforeFinal { get; }
        public int EstimatedFinalScore { get; }
        public double ScoreOpportunity { get; }
        public double StopDecisionPressure { get; }
        public int NoviceEstimatedScore { get; }
        public int SkilledEstimatedScore { get; }
        public int BestEstimatedScore { get; }
        public int SkillScoreGap { get; }
        public int ScoreCeilingEstimate { get; }
        public int StreakPotential { get; }
        public double MoveScarcity { get; }
        public double DeadEndRisk { get; }
        public double RedrawSensitivity { get; }
        public int LookaheadGain { get; }
        public IReadOnlyList<PuzzleSkillSimulationReport> SkillSimulations { get; }
        public PuzzleRolloutSummary TypicalRollouts { get; }
        public PuzzleRolloutSummary PeakTypicalRollouts { get; }
        public PuzzleRolloutSummary TimeBoostedTypicalRollouts { get; }
        public PuzzleRolloutSummary TimeBoostedPeakTypicalRollouts { get; }
        public double TypicalAverageUndos { get; }
        public int InitialAvailableActions { get; }
        public int InitiallyBlockedMatches { get; }
        public int StockMatchDependencies { get; }
        public int DeepBoardMatchDependencies { get; }
        public int EstimatedTargetScore { get; }
        public IReadOnlyList<string> Notes { get; }
    }
}
