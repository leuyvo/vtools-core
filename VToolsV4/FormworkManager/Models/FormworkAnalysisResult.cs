// Project: vtools-core
// Component: Formwork Manager
// Purpose: Summarizes formwork area, volume, and element counts.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.FormworkManager.Models
{
    /// <summary>
    /// Result of formwork analysis operation.
    /// </summary>
    public sealed class FormworkAnalysisResult
    {
        public double TotalFormworkArea { get; set; } = 0;
        public double TotalVolume { get; set; } = 0;
        public int ElementCount { get; set; } = 0;
        public string StatusMessage { get; set; } = string.Empty;
    }
}
