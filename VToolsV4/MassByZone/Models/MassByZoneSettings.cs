// Project: vtools-core
// Component: Mass By Zone
// Purpose: Stores link scope, output geometry type, category filters, and selected parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.MassByZone.Models
{
    /// <summary>
    /// Clean DTO for tool settings that can be persisted to JSON.
    /// </summary>
    public sealed class MassByZoneSettings
    {
        public bool ApplyToAllElementsInLinkedProject { get; set; } = true;
        public bool MakeGenericModel { get; set; }
        public bool UseAllCategories { get; set; } = true;
        public List<long> SelectedCategoryIds { get; set; } = [];
        public List<string> SelectedParameterNames { get; set; } = [];
    }
}
