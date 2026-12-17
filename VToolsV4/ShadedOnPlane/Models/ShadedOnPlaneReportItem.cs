// Project: vtools-core
// Component: Shaded On Plane
// Purpose: Records a shade generation result or issue and its related elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ShadedOnPlane.Models
{
    public sealed class ShadedOnPlaneReportItem
    {
        public ShadedOnPlaneReportItem(
            int codeNumber,
            long mainElementId,
            string reportType,
            string reportLevel,
            string category,
            string message,
            IReadOnlyList<long>? relatedElementIds = null)
        {
            CodeNumber = codeNumber;
            MainElementId = mainElementId;
            ReportTypeCode = reportType;
            ReportLevelCode = reportLevel;
            Category = category;
            Message = message;
            RelatedElementIds = relatedElementIds ?? [];
        }

        public int CodeNumber { get; }
        public string Code => $"#S{CodeNumber:D3}";
        public long MainElementId { get; }
        internal string ReportTypeCode { get; }
        public string ReportType => TranslateReportLabel(ReportTypeCode);
        internal string ReportLevelCode { get; }
        public string ReportLevel => TranslateReportLabel(ReportLevelCode);
        public string Category { get; }
        public string Message { get; }
        public IReadOnlyList<long> RelatedElementIds { get; }
        public bool IsIssue => !string.Equals(ReportTypeCode, "Success", System.StringComparison.OrdinalIgnoreCase);
    }
}
