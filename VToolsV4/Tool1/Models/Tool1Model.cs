// Project: vtools-core
// Component: Tool1 sample
// Purpose: Defines sample work items, decision results, and scoring rules.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

#if DEBUG
using System;
using System.Collections.Generic;
using System.Linq;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Tool1.Models
{
    public class BusinessRuleResult
    {
        public string Summary { get; set; } = string.Empty;
        public List<Tool1Decision> Decisions { get; } = [];
        public List<string> Warnings { get; } = [];
    }

    public sealed record Tool1Decision(
        string Name,
        string Priority,
        string Risk,
        int Effort,
        int Score,
        string Decision
    );

    /// <summary>
    /// Model for Tool 1 - Example data model
    /// </summary>
    public class Tool1Model
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public double Value { get; set; }

        public Tool1Model()
        {
            Name = "Sample Item";
            Description = "This is an example model for Tool 1";
            Value = 0.0;
        }

        public BusinessRuleResult ProcessComplexScenario(string rawInput)
        {
            var result = new BusinessRuleResult();

            if (string.IsNullOrWhiteSpace(rawInput))
            {
                result.Summary = Translate("Tool1_NoInput");
                return result;
            }

            var rows = rawInput.Split(['\n', ';'], StringSplitOptions.RemoveEmptyEntries);
            var totalScore = 0;
            var approvals = 0;

            foreach (var row in rows)
            {
                var parts = row.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                               .Select(p => p.Trim())
                               .ToArray();

                if (parts.Length == 0)
                {
                    result.Warnings.Add(Translate("Tool1_SkippedBlankLine"));
                    continue;
                }

                var name = parts[0];
                var priorityTag = GetTag(parts, "priority");
                var riskTag = GetTag(parts, "risk");
                var effortTag = GetTag(parts, "effort");

                var priority = string.IsNullOrWhiteSpace(priorityTag) ? "medium" : priorityTag;
                var risk = string.IsNullOrWhiteSpace(riskTag) ? "medium" : riskTag;
                var effort = ParseEffort(effortTag);

                var priorityScore = ScorePriority(priority);
                var riskScore = ScoreRisk(risk);
                var score = priorityScore + riskScore + effort;

                var requiresApproval = priorityScore >= 3 && riskScore >= 3;
                if (requiresApproval)
                {
                    approvals++;
                }

                totalScore += score;

                result.Decisions.Add(new Tool1Decision(name, DisplayRating(priority), DisplayRating(risk), effort, score,
                    Translate(requiresApproval ? "Tool1_RequiresApproval" : "Tool1_StandardProcessing")));

                if (parts.Length < 3)
                {
                    result.Warnings.Add(Translate("Tool1_MissingFields", name));
                }
            }

            Value = totalScore;
            result.Summary = Translate("Tool1_Summary", rows.Length, totalScore, approvals > 0
                ? Translate("Tool1_ApprovalCount", approvals)
                : Translate("Tool1_NoApprovals"));

            return result;
        }

        private static string DisplayRating(string value)
        {
            if (!Instance.IsVietnamese)
                return value;

            return value.ToLowerInvariant() switch
            {
                "low" => Translate("Tool1_PriorityLow"),
                "medium" => Translate("Tool1_PriorityMedium"),
                "high" => Translate("Tool1_PriorityHigh"),
                _ => value
            };
        }

        private static string GetTag(string[] parts, string key)
        {
            var match = parts.FirstOrDefault(p => p.StartsWith($"{key}=", StringComparison.OrdinalIgnoreCase));
            return match?.Split('=').Skip(1).FirstOrDefault() ?? string.Empty;
        }

        private static int ParseEffort(string rawEffort)
        {
            if (!string.IsNullOrWhiteSpace(rawEffort) && int.TryParse(rawEffort, out var effort))
            {
                return MathCompat.Clamp(effort, 1, 5);
            }

            return 1;
        }

        private static int ScorePriority(string priority) =>
            priority.Equals("high", StringComparison.OrdinalIgnoreCase) ? 3 :
            priority.Equals("medium", StringComparison.OrdinalIgnoreCase) ? 2 : 1;

        private static int ScoreRisk(string risk) =>
            risk.Equals("high", StringComparison.OrdinalIgnoreCase) ? 3 :
            risk.Equals("medium", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
    }
}
#endif
