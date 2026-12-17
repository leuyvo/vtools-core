// Project: vtools-core
// Component: Mass By Zone
// Purpose: Tracks the identity and selection state of a parameter available for transfer.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for parameter information - no Revit API dependencies.
    /// </summary>
    public sealed class MassByZoneParameterInfo(long id, System.Guid guid, string name)
    {
        public long Id { get; } = id;
        public System.Guid Guid { get; } = guid;
        public string Name { get; } = name;
        public bool IsSelected { get; set; }

        public bool IsSharedParameter => Guid != System.Guid.Empty;
        public bool IsBuiltInParameter => Guid == System.Guid.Empty && Id > 0;

        public override string ToString() => Name;
    }
}
