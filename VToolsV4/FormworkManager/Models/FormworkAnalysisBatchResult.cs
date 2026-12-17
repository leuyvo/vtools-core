// Project: vtools-core
// Component: Formwork Manager
// Purpose: Groups formwork analysis updates by element and summaries by category.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.FormworkManager.Models
{
    public sealed class FormworkAnalysisBatchResult
    {
        public Dictionary<string, FormworkItemUpdate> ItemUpdatesByUniqueId { get; init; } = [];
        public Dictionary<int, FormworkAnalysisResult> SummaryByCategoryId { get; init; } = [];
    }
}
