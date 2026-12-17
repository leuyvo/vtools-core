// Project: vtools-core
// Component: Excavation
// Purpose: Records an excavation or backfill outcome and related model elements.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.Excavation.Models
{
    public sealed class ExcavationReportItem
    {
        public ExcavationReportItem(
            int code,
            long mainElementId,
            string reportType,
            string category,
            string message,
            IReadOnlyList<long>? relatedElementIds = null)
        {
            Code = code;
            MainElementId = mainElementId;
            ReportTypeCode = reportType;
            Category = category;
            Message = message;
            RelatedElementIds = relatedElementIds ?? [];
        }

        public int Code { get; }
        public long MainElementId { get; }
        internal string ReportTypeCode { get; }
        public string ReportType => TranslateReportLabel(ReportTypeCode);
        public string ReportLevel => TranslateReportLabel("Tool");
        public string Category { get; }
        public string Message { get; }
        public IReadOnlyList<long> RelatedElementIds { get; }
        public bool IsIssue => !string.Equals(ReportTypeCode, "Success", System.StringComparison.OrdinalIgnoreCase);
    }
}
