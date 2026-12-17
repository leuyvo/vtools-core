// Project: vtools-core
// Component: Revit API compatibility
// Purpose: Provides the version-specific API adapter for Revit 2026.
// Original author: Lê Uy Võ
// Website: https://leuyvo.com

namespace VToolsV4.Core.Adapters
{
    /// <summary>
    /// Adapter implementation for Revit 2026 API
    /// Inherits common functionality from base class
    /// Override methods here if Revit 2026 has specific API differences
    /// </summary>
    public class RevitApiAdapter2026 : RevitApiAdapterBase
    {
        public override string RevitVersion => "2026";

        // All common methods are inherited from RevitApiAdapterBase
        // Override specific methods here if Revit 2026 has unique API behavior
        
        // Example of how to override a method for version-specific behavior:
        // public override double GetElementArea(Element element)
        // {
        //     // Implement Revit 2026-specific area calculation if needed
        //     return base.GetElementArea(element);
        // }
    }
}
