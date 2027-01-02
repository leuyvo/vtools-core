// Project: vtools-core
// Component: Property Selection
// Purpose: Captures the current selection scope, source element count, and available parameters.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

using System.Collections.Generic;

namespace VToolsV4.PropertySelection.Models
{
    public sealed class PropertySelectionSnapshot
    {
        public PropertySelectionSnapshot(
            IReadOnlyList<PropertySelectionParameter> parameters,
            int sourceElementCount,
            string scopeDescription,
            IReadOnlyList<PropertySelectionValue> categories
        )
        {
            Parameters = parameters;
            SourceElementCount = sourceElementCount;
            ScopeDescription = scopeDescription;
            Categories = categories;
        }

        public IReadOnlyList<PropertySelectionParameter> Parameters { get; }
        public int SourceElementCount { get; }
        public string ScopeDescription { get; }
        public IReadOnlyList<PropertySelectionValue> Categories { get; }
    }
}
