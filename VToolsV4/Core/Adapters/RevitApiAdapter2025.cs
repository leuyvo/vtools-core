// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Provides the version-specific API adapter for Revit 2025.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Adapter implementation for Revit 2025 API
    /// Inherits common functionality from base class
    /// Override methods here if Revit 2025 has specific API differences
    /// </summary>
    public class RevitApiAdapter2025 : RevitApiAdapterBase
    {
        public override string RevitVersion => "2025";

        // All common methods are inherited from RevitApiAdapterBase
        // Override specific methods here if Revit 2025 has unique API behavior
    }
}
