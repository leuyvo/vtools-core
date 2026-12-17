// Project: vtools-core
// Component: Mass By Zone
// Purpose: Identifies a mass element and its display name as a division zone.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for zone (mass) information.
    /// </summary>
    public sealed class ZoneInfo(long elementId, string zoneName)
    {
        public long ElementId { get; } = elementId;
        public string ZoneName { get; } = zoneName;

        public override string ToString() => ZoneName;
    }
}
