// Project: vtools-core
// Component: Mass By Zone
// Purpose: Identifies a linked model instance and tracks whether it is selected.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for Revit link instance information - no Revit API dependencies.
    /// </summary>
    public sealed class RevitLinkInfo(long linkInstanceId, string linkName)
    {
        public long LinkInstanceId { get; } = linkInstanceId;
        public string LinkName { get; } = linkName;
        public bool IsSelected { get; set; }

        public override string ToString() => LinkName;
    }
}
