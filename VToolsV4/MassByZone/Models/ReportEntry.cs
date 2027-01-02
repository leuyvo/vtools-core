// Project: vtools-core
// Component: Mass By Zone
// Purpose: Records a zone division message for an affected element or category.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com
using static VToolsV4.Core.LocalizationManager;

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for a report entry from the divide operation.
    /// </summary>
    public sealed class ReportEntry(long elementId, string category, string message, ReportEntryType entryType)
    {
        public long ElementId { get; } = elementId;
        public string Category { get; } = category;
        public string Message { get; } = message;
        public string SourceDocument { get; init; } = string.Empty;
        public string SourceElementName { get; init; } = string.Empty;
        public string ZoneName { get; init; } = string.Empty;
        public LinkedElementKey? SourceElement { get; init; }
        public string SourceLabel => SourceElement is { } source
            ? $"{SourceDocument} · {source.LinkInstanceId}:{source.LinkedElementId}"
            : string.Empty;
        public string EntryType => TranslateReportLabel(EntryTypeCode.ToString());
        internal ReportEntryType EntryTypeCode { get; } = entryType;
    }

    public enum ReportEntryType
    {
        Success = 1,
        Fail = 2,
        Error = 3,
        Missing = 4
    }
}
