// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Summarizes generated formwork, geometry operations, surface area, and report entries.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.ModellingFormwork.Models
{
    public sealed class ModellingFormworkRunResult
    {
        public int TotalElements { get; init; }
        public int ProcessedElements { get; init; }
        public int CreatedFormwork { get; init; }
        public int IntersectionOperations { get; init; }
        public int DeletedEmptyFormwork { get; init; }
        public double TotalAreaInternal { get; init; }
        public double TotalAreaSquareMeters { get; init; }
        public bool WasCanceled { get; init; }
        public string StatusMessage { get; init; } = string.Empty;
        public IReadOnlyList<ModellingFormworkReportItem> Reports { get; init; } = [];
    }
}
