using System.IO;
using System.Text;
using SolitaireSummit.Core;
using UnityEditor;
using UnityEngine;

namespace SolitaireSummit.EditorTools
{
    public static class PuzzleDifficultyReportMenu
    {
        private const int DefaultSeedCount = 100;
        private const string OutputPath = "Docs/puzzle-difficulty-report.csv";

        [MenuItem("Solivere/Analysis/Generate 100 Seed Difficulty Report")]
        public static void GenerateDefaultReport()
        {
            GenerateReport(OutputPath, DefaultSeedCount);
        }

        public static void GenerateReport(string outputPath, int seedCount)
        {
            var config = GameConfig.Standard();
            var builder = new StringBuilder();
            builder.AppendLine("seed,difficulty_score,peak_difficulty_score,tier,estimated_target_score,estimated_final_score,score_ceiling,score_opportunity,stop_decision_pressure,move_scarcity,dead_end_risk,redraw_sensitivity,streak_potential,lookahead_gain,novice_score,skilled_score,best_score,skill_gap,greedy_solved,greedy_clear_rate,greedy_moves,greedy_draws,greedy_redraws,greedy_score_before_final,typical_clear_rate,typical_timeout_rate,typical_fail_rate,typical_median_score,typical_p10_score,peak_typical_clear_rate,peak_typical_timeout_rate,peak_typical_fail_rate,time_boost_typical_fail_rate,time_boost_peak_typical_fail_rate,typical_average_undos,initial_actions,blocked_matches,stock_dependencies,deep_board_dependencies,notes");

            for (var seed = 1; seed <= seedCount; seed++)
            {
                var report = PuzzleDifficultyEvaluator.Analyze(config, seed);
                builder.Append(seed).Append(',');
                builder.Append(report.DifficultyScore.ToString("0.##")).Append(',');
                builder.Append(report.PeakDifficultyScore.ToString("0.##")).Append(',');
                builder.Append(report.Tier).Append(',');
                builder.Append(report.EstimatedTargetScore).Append(',');
                builder.Append(report.EstimatedFinalScore).Append(',');
                builder.Append(report.ScoreCeilingEstimate).Append(',');
                builder.Append(report.ScoreOpportunity.ToString("0.###")).Append(',');
                builder.Append(report.StopDecisionPressure.ToString("0.###")).Append(',');
                builder.Append(report.MoveScarcity.ToString("0.###")).Append(',');
                builder.Append(report.DeadEndRisk.ToString("0.###")).Append(',');
                builder.Append(report.RedrawSensitivity.ToString("0.###")).Append(',');
                builder.Append(report.StreakPotential).Append(',');
                builder.Append(report.LookaheadGain).Append(',');
                builder.Append(report.NoviceEstimatedScore).Append(',');
                builder.Append(report.SkilledEstimatedScore).Append(',');
                builder.Append(report.BestEstimatedScore).Append(',');
                builder.Append(report.SkillScoreGap).Append(',');
                builder.Append(report.GreedySolved).Append(',');
                builder.Append(report.GreedyPyramidClearRate.ToString("0.###")).Append(',');
                builder.Append(report.GreedyMoves).Append(',');
                builder.Append(report.GreedyDraws).Append(',');
                builder.Append(report.GreedyRedraws).Append(',');
                builder.Append(report.GreedyScoreBeforeFinal).Append(',');
                builder.Append(report.TypicalRollouts.ClearRate.ToString("0.###")).Append(',');
                builder.Append(report.TypicalRollouts.TimeoutRate.ToString("0.###")).Append(',');
                builder.Append(report.TypicalRollouts.FailRate.ToString("0.###")).Append(',');
                builder.Append(report.TypicalRollouts.MedianScore).Append(',');
                builder.Append(report.TypicalRollouts.Percentile10Score).Append(',');
                builder.Append(report.PeakTypicalRollouts.ClearRate.ToString("0.###")).Append(',');
                builder.Append(report.PeakTypicalRollouts.TimeoutRate.ToString("0.###")).Append(',');
                builder.Append(report.PeakTypicalRollouts.FailRate.ToString("0.###")).Append(',');
                builder.Append(report.TimeBoostedTypicalRollouts.FailRate.ToString("0.###")).Append(',');
                builder.Append(report.TimeBoostedPeakTypicalRollouts.FailRate.ToString("0.###")).Append(',');
                builder.Append(report.TypicalAverageUndos.ToString("0.##")).Append(',');
                builder.Append(report.InitialAvailableActions).Append(',');
                builder.Append(report.InitiallyBlockedMatches).Append(',');
                builder.Append(report.StockMatchDependencies).Append(',');
                builder.Append(report.DeepBoardMatchDependencies).Append(',');
                builder.Append(EscapeCsv(string.Join(" | ", report.Notes))).AppendLine();
            }

            var directory = Path.GetDirectoryName(outputPath);
            if (!string.IsNullOrEmpty(directory))
            {
                Directory.CreateDirectory(directory);
            }

            File.WriteAllText(outputPath, builder.ToString());
            AssetDatabase.Refresh();
            Debug.Log("Generated SolitaireSummit puzzle difficulty report: " + outputPath);
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "";
            }

            if (!value.Contains(",") && !value.Contains("\"") && !value.Contains("\n"))
            {
                return value;
            }

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
