// Project: vtools-core
// Component: Mass By Zone
// Purpose: Summarizes processed zones and elements, created results, and division reports.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Holds the result of the mass-by-zone division operation.
    /// </summary>
    public sealed class DivisionResult
    {
        public int TotalZones { get; set; }
        public int ProcessedZones { get; set; }
        public int TotalElements { get; set; }
        public int ProcessedElements { get; set; }
        public int CreatedDividedElements { get; set; }
        public List<ReportEntry> ReportEntries { get; set; } = [];
        public bool IsCancelled { get; set; }
    }
}
