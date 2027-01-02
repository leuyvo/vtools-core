// Project: vtools-core
// Component: Modelling Formwork
// Purpose: Records a formwork generation result for a host or linked element.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.ModellingFormwork.Models
{
    public sealed class ModellingFormworkReportItem
    {
        public ModellingFormworkReportItem(
            int codeNumber,
            long elementId,
            long linkInstanceId,
            long linkedElementId,
            string reportType,
            string reportLevel,
            string category,
            string message,
            bool isLinkedElement = false)
        {
            CodeNumber = codeNumber;
            ElementId = elementId;
            LinkInstanceId = linkInstanceId;
            LinkedElementId = linkedElementId;
            ReportTypeCode = reportType;
            ReportLevelCode = reportLevel;
            Category = category;
            Message = message;
            IsLinkedElement = isLinkedElement;
        }

        public int CodeNumber { get; }
        public string ErrorCode => "#E" + CodeNumber.ToString("D3");
        public long ElementId { get; }
        public long LinkInstanceId { get; }
        public long LinkedElementId { get; }
        internal string ReportTypeCode { get; }
        public string ReportType => TranslateReportLabel(ReportTypeCode);
        internal string ReportLevelCode { get; }
        public string ReportLevel => TranslateReportLabel(ReportLevelCode);
        public string Category { get; }
        public string Message { get; }
        public bool IsLinkedElement { get; }
        public string SourceDocument { get; internal set; } = string.Empty;
        public string SourceElement => LinkedElementId > 0 ? $"{LinkInstanceId}:{LinkedElementId}" : string.Empty;
        public long? HostElementId => ElementId > 0 ? ElementId : null;
        public string DisplayElementId => ElementId > 0 ? ElementId.ToString() : $"{LinkInstanceId}:{LinkedElementId}";
        public bool IsIssue => !string.Equals(ReportTypeCode, "Success", System.StringComparison.OrdinalIgnoreCase);
    }
}
